using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;

namespace AntigravityHUD.Shared.Services;

public sealed class AppUpdateService
{
    public const string DefaultReleaseFeedUrl = "https://api.github.com/repos/lionelvasko/AntigravityHUD/releases/latest";
    public const string UpdateTokenEnvVar = "ANTIGRAVITYHUD_UPDATE_TOKEN";

    private static readonly HashSet<string> TrustedTokenHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "api.github.com",
        "github.com",
        "objects.githubusercontent.com",
        "release-assets.githubusercontent.com"
    };

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
    };

    static AppUpdateService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd($"AntigravityHUD/{GetCurrentAppVersion()}");
    }

    public static string GetCurrentAppVersion()
    {
        var v = Assembly.GetEntryAssembly()?.GetName().Version
                ?? typeof(AppUpdateService).Assembly.GetName().Version;
        if (v is null) return "1.2.0";
        return v.Build >= 0 ? $"{v.Major}.{v.Minor}.{v.Build}" : $"{v.Major}.{v.Minor}.0";
    }

    internal static bool IsTrustedTokenHost(Uri uri) =>
        string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
        TrustedTokenHosts.Contains(uri.Host);

    internal static bool IsAllowedFeedOrDownloadUri(string? url, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed)) return false;
        if (string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(parsed.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
        {
            uri = parsed;
            return true;
        }
        return false;
    }

    private static void AttachAuthIfTrusted(HttpRequestMessage req, Uri targetUri)
    {
        if (!IsTrustedTokenHost(targetUri)) return;
        var token = Environment.GetEnvironmentVariable(UpdateTokenEnvVar);
        if (!string.IsNullOrWhiteSpace(token))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
    }

    private static string SanitizeVersionSegment(string version)
    {
        var clean = new string(version.Where(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_').ToArray());
        return string.IsNullOrWhiteSpace(clean) ? "unknown" : clean;
    }

    public static AppUpdateInfo? ParseReleaseJson(string json, string currentVersion)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tagName = GetString(root, "tag_name");
            if (string.IsNullOrWhiteSpace(tagName)) return null;

            var latestVer = tagName.Trim().TrimStart('v', 'V');
            var cleanCurrent = currentVersion.Trim().TrimStart('v', 'V');
            if (!HudFormatters.IsNewerVersion(latestVer, cleanCurrent))
                return null;

            string? downloadUrl = null;
            string? sha256Url = null;

            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = GetString(asset, "name");
                    var url = GetString(asset, "browser_download_url");
                    if (string.IsNullOrWhiteSpace(url)) continue;

                    if (name.Equals(InstallManifestService.SetupExeName, StringComparison.OrdinalIgnoreCase))
                        downloadUrl = url;
                    else if (name.Equals(InstallManifestService.SetupExeName + ".sha256", StringComparison.OrdinalIgnoreCase))
                        sha256Url = url;
                }
            }

            if (string.IsNullOrWhiteSpace(downloadUrl))
                return null;

            DateTimeOffset? publishedAt = null;
            var pubStr = GetString(root, "published_at");
            if (!string.IsNullOrWhiteSpace(pubStr) && DateTimeOffset.TryParse(pubStr, out var dto))
                publishedAt = dto.ToUniversalTime();

            var htmlUrl = GetString(root, "html_url");
            var releaseName = GetString(root, "name");
            if (string.IsNullOrWhiteSpace(releaseName)) releaseName = $"v{latestVer}";

            return new AppUpdateInfo(
                CurrentVersion: cleanCurrent,
                LatestVersion: latestVer,
                DownloadUrl: downloadUrl,
                Sha256Url: sha256Url,
                ReleaseNotesUrl: string.IsNullOrWhiteSpace(htmlUrl) ? "https://github.com/lionelvasko/AntigravityHUD/releases" : htmlUrl,
                ReleaseName: releaseName,
                PublishedAtUtc: publishedAt);
        }
        catch
        {
            return null;
        }
    }

    public async Task<AppUpdateInfo?> CheckForUpdateAsync(
        UserSettings settings,
        string? currentVersionOverride = null,
        CancellationToken ct = default)
    {
        var currentVersion = string.IsNullOrWhiteSpace(currentVersionOverride)
            ? GetCurrentAppVersion()
            : currentVersionOverride;

        var feedUrl = string.IsNullOrWhiteSpace(settings.UpdateFeedUrl)
            ? DefaultReleaseFeedUrl
            : settings.UpdateFeedUrl.Trim();

        try
        {
            string? json = null;

            if (!IsAllowedFeedOrDownloadUri(feedUrl, out var feedUri) || feedUri is null)
                return null;

            if (string.Equals(feedUri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
            {
                if (!File.Exists(feedUri.LocalPath)) return null;
                json = await File.ReadAllTextAsync(feedUri.LocalPath, ct);
            }
            else
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, feedUri);
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
                AttachAuthIfTrusted(req, feedUri);

                using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
                if (resp.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    return null;

                if (!resp.IsSuccessStatusCode)
                    return null;

                json = await resp.Content.ReadAsStringAsync(ct);
            }

            return string.IsNullOrWhiteSpace(json) ? null : ParseReleaseJson(json, currentVersion);
        }
        catch
        {
            // Never block startup on offline/private-repo/timeout failures
            return null;
        }
    }

    public static bool VerifySha256(string filePath, string expectedHashText)
    {
        if (!File.Exists(filePath) || string.IsNullOrWhiteSpace(expectedHashText))
            return false;

        var token = expectedHashText
            .Trim()
            .Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(token) || token.Length != 64)
            return false;

        using var stream = File.OpenRead(filePath);
        var hashBytes = SHA256.HashData(stream);
        var actualHex = Convert.ToHexString(hashBytes);
        return actualHex.Equals(token, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<string?> DownloadUpdateInstallerAsync(
        AppUpdateInfo update,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        // Fail-closed: refuse to download/execute an installer without a SHA-256 checksum URL
        if (string.IsNullOrWhiteSpace(update.Sha256Url))
            return null;

        if (!IsAllowedFeedOrDownloadUri(update.DownloadUrl, out var downloadUri) || downloadUri is null)
            return null;

        if (!IsAllowedFeedOrDownloadUri(update.Sha256Url, out var shaUri) || shaUri is null)
            return null;

        var updatesRoot = Path.Combine(
            SettingsAndStartupService.ResolveSharedDataDirectory(),
            "updates",
            $"{SanitizeVersionSegment(update.LatestVersion)}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(updatesRoot);
        var targetExe = Path.Combine(updatesRoot, InstallManifestService.SetupExeName);

        try
        {
            if (string.Equals(downloadUri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
            {
                if (!File.Exists(downloadUri.LocalPath))
                {
                    TryDeleteDirectory(updatesRoot);
                    return null;
                }
                File.Copy(downloadUri.LocalPath, targetExe, overwrite: true);
                progress?.Report(0.85);
            }
            else
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, downloadUri);
                AttachAuthIfTrusted(req, downloadUri);

                using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    TryDeleteDirectory(updatesRoot);
                    return null;
                }

                long total = resp.Content.Headers.ContentLength ?? -1;
                await using var netStream = await resp.Content.ReadAsStreamAsync(ct);
                await using var fileStream = File.Create(targetExe);

                var buffer = new byte[81920];
                long readTotal = 0;
                int read;
                while ((read = await netStream.ReadAsync(buffer, ct)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
                    readTotal += read;
                    if (total > 0)
                        progress?.Report(Math.Clamp((double)readTotal / total * 0.9, 0.0, 0.9));
                }
            }

            string? expectedText = await ReadTextUrlAsync(shaUri, ct);
            if (expectedText is null || !VerifySha256(targetExe, expectedText))
            {
                TryDeleteDirectory(updatesRoot);
                return null;
            }

            progress?.Report(1.0);
            return targetExe;
        }
        catch
        {
            TryDeleteDirectory(updatesRoot);
            return null;
        }
    }

    public static bool LaunchSilentUpdate(string setupExePath, bool relaunchTray, bool relaunchDesktop)
    {
        if (!File.Exists(setupExePath)) return false;

        try
        {
            var args = "--update --silent";
            if (relaunchTray) args += " --relaunch-tray";
            if (relaunchDesktop) args += " --relaunch-desktop";

            Process.Start(new ProcessStartInfo
            {
                FileName = setupExePath,
                Arguments = args,
                UseShellExecute = true
            });
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool LaunchModifyInstaller()
    {
        var setupExe = InstallManifestService.FindInstalledSetupExe();
        if (string.IsNullOrWhiteSpace(setupExe)) return false;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = setupExe,
                Arguments = "--modify",
                UseShellExecute = true
            });
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<string?> ReadTextUrlAsync(Uri uri, CancellationToken ct)
    {
        try
        {
            if (string.Equals(uri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
            {
                return File.Exists(uri.LocalPath) ? await File.ReadAllTextAsync(uri.LocalPath, ct) : null;
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                return null;

            using var req = new HttpRequestMessage(HttpMethod.Get, uri);
            AttachAuthIfTrusted(req, uri);

            using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
            return resp.IsSuccessStatusCode ? await resp.Content.ReadAsStringAsync(ct) : null;
        }
        catch
        {
            return null;
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); } catch { }
    }

    private static string GetString(JsonElement obj, string prop)
    {
        if (obj.TryGetProperty(prop, out var el) && el.ValueKind == JsonValueKind.String)
            return el.GetString() ?? "";
        return "";
    }
}
