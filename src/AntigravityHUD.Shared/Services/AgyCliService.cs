using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;

namespace AntigravityHUD.Shared.Services;

public sealed class AgyCliService
{
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(18);

    public string? FindAgyExecutable()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        string[] candidates =
        [
            Path.Combine(localAppData, "agy", "bin", "agy.exe"),
            Path.Combine(appData, "Antigravity", "bin", "agy.exe"),
            Path.Combine(userProfile, ".gemini", "antigravity", "bin", "agy.exe")
        ];

        foreach (var path in candidates)
        {
            if (File.Exists(path)) return path;
        }

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var trimmed = dir.Trim();
                var exe = Path.Combine(trimmed, "agy.exe");
                if (File.Exists(exe)) return exe;
            }
            catch { }
        }

        return null;
    }

    public async Task<UsageSnapshot> FetchUsageSnapshotAsync(CancellationToken ct = default)
    {
        var snapshot = new UsageSnapshot
        {
            FetchedAtUtc = DateTimeOffset.UtcNow
        };

        var agyPath = FindAgyExecutable();
        if (string.IsNullOrEmpty(agyPath))
        {
            snapshot.ErrorMessage = "`agy` CLI not found. Install in PowerShell: irm https://antigravity.google/cli/install.ps1 | iex";
            return snapshot;
        }

        var usageTask = RunCommandAsync(agyPath, ["-p", "/usage", "--output-format", "json"], ct);
        var creditsTask = RunCommandAsync(agyPath, ["-p", "/credits", "--output-format", "json"], ct);
        var modelsTask = RunCommandAsync(agyPath, ["models"], ct);
        var versionTask = RunCommandAsync(agyPath, ["--version"], ct);

        await Task.WhenAll(usageTask, creditsTask, modelsTask, versionTask);

        // 1. Version
        var verResult = versionTask.Result;
        if (verResult.ExitCode == 0 && !string.IsNullOrWhiteSpace(verResult.Stdout))
        {
            snapshot.InstalledCliVersion = verResult.Stdout.Trim().Split('\n')[0].Trim();
        }

        // 2. Usage (primary: -p /usage --output-format json; fallback: usage --json for newer CLI)
        var usageResult = usageTask.Result;
        if (usageResult.ExitCode == 0 && TryParseUsageJson(usageResult.Stdout, snapshot.Groups))
        {
            // Parsed successfully
        }
        else
        {
            var fallback = await RunCommandAsync(agyPath, ["usage", "--json"], ct);
            if (fallback.ExitCode == 0 && TryParseUsageJson(fallback.Stdout, snapshot.Groups))
            {
                // Parsed via fallback
            }
            else
            {
                var err = !string.IsNullOrWhiteSpace(usageResult.Stderr)
                    ? usageResult.Stderr.Trim()
                    : usageResult.Stdout.Trim();
                if (string.IsNullOrWhiteSpace(err)) err = "Failed to fetch account quotas.";
                snapshot.ErrorMessage = ShortenError(err);
            }
        }

        // 3. Credits
        var creditsResult = creditsTask.Result;
        if (creditsResult.ExitCode == 0)
        {
            TryParseCreditsJson(creditsResult.Stdout, snapshot);
        }

        // 4. Models
        var modelsResult = modelsTask.Result;
        if (modelsResult.ExitCode == 0)
        {
            ParseModelsOutput(modelsResult.Stdout, snapshot);
        }

        return snapshot;
    }

    public static bool TryParseUsageJson(string rawJson, List<QuotaGroup> output)
    {
        if (string.IsNullOrWhiteSpace(rawJson)) return false;

        try
        {
            using var doc = JsonDocument.Parse(ExtractJsonObject(rawJson));
            var root = doc.RootElement;

            JsonElement groupsElem = default;
            bool foundGroups = false;

            if (root.TryGetProperty("command", out var cmd) &&
                cmd.TryGetProperty("data", out var data) &&
                data.TryGetProperty("groups", out groupsElem))
            {
                foundGroups = true;
            }
            else if (root.TryGetProperty("groups", out groupsElem))
            {
                foundGroups = true;
            }

            if (!foundGroups || groupsElem.ValueKind != JsonValueKind.Array)
                return false;

            output.Clear();
            foreach (var g in groupsElem.EnumerateArray())
            {
                var group = new QuotaGroup
                {
                    Name = GetString(g, "name"),
                    Description = GetString(g, "description")
                };

                if (g.TryGetProperty("buckets", out var buckets) && buckets.ValueKind == JsonValueKind.Array)
                {
                    foreach (var b in buckets.EnumerateArray())
                    {
                        var bucket = new QuotaBucket
                        {
                            Id = GetString(b, "id"),
                            Name = GetString(b, "name"),
                            Window = GetString(b, "window"),
                            Description = GetString(b, "description"),
                            RemainingFraction = b.TryGetProperty("remaining_fraction", out var rf) && rf.TryGetDouble(out var d)
                                ? d
                                : 1.0
                        };

                        var resetStr = GetString(b, "reset_time");
                        if (!string.IsNullOrWhiteSpace(resetStr) &&
                            DateTimeOffset.TryParse(resetStr, out var dto))
                        {
                            bucket.ResetTimeUtc = dto.ToUniversalTime();
                        }

                        group.Buckets.Add(bucket);
                    }
                }

                if (group.Buckets.Count > 0)
                    output.Add(group);
            }

            return output.Count > 0;
        }
        catch
        {
            return false;
        }
    }

    public static void TryParseCreditsJson(string rawJson, UsageSnapshot snapshot)
    {
        if (string.IsNullOrWhiteSpace(rawJson)) return;
        try
        {
            using var doc = JsonDocument.Parse(ExtractJsonObject(rawJson));
            var root = doc.RootElement;
            if (root.TryGetProperty("command", out var cmd) &&
                cmd.TryGetProperty("data", out var data))
            {
                if (data.TryGetProperty("remaining_credits", out var rc) && rc.TryGetDouble(out var credits))
                {
                    snapshot.RemainingCredits = credits;
                }
                var uri = GetString(data, "upgrade_uri");
                if (HudFormatters.TryValidateExternalHttpsUrl(uri, out var validUri))
                {
                    snapshot.CreditsUpgradeUri = validUri!.AbsoluteUri;
                }
            }
        }
        catch { }
    }

    public static void ParseModelsOutput(string stdout, UsageSnapshot snapshot)
    {
        if (string.IsNullOrWhiteSpace(stdout)) return;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in stdout.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var tabIdx = rawLine.IndexOf('\t');
            if (tabIdx <= 0) continue;

            var id = rawLine[..tabIdx].Trim();
            var display = rawLine[(tabIdx + 1)..].Trim();
            if (string.IsNullOrWhiteSpace(id) || !seen.Add(id)) continue;

            snapshot.AvailableModelIds.Add(id);
            snapshot.AvailableModels.Add(new AgyModelEntry
            {
                Id = id,
                DisplayName = string.IsNullOrWhiteSpace(display) ? id : display
            });
        }
    }

    private static string ExtractJsonObject(string raw)
    {
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start >= 0 && end > start)
            return raw[start..(end + 1)];
        return raw;
    }

    private static string GetString(JsonElement obj, string prop)
    {
        if (obj.TryGetProperty(prop, out var el) && el.ValueKind == JsonValueKind.String)
            return el.GetString() ?? "";
        return "";
    }

    private static string ShortenError(string text)
    {
        var single = text.Replace("\r", " ").Replace("\n", " ").Trim();
        return single.Length > 140 ? single[..137] + "..." : single;
    }

    private readonly record struct ProcessResult(int ExitCode, string Stdout, string Stderr);

    private static async Task<ProcessResult> RunCommandAsync(string exePath, string[] args, CancellationToken ct)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            foreach (var arg in args) psi.ArgumentList.Add(arg);

            using var process = new Process { StartInfo = psi };
            if (!process.Start())
                return new ProcessResult(-1, "", "Failed to start process.");

            var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
            var stderrTask = process.StandardError.ReadToEndAsync(ct);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(CommandTimeout);

            try
            {
                await process.WaitForExitAsync(timeoutCts.Token);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                try { await Task.WhenAll(stdoutTask, stderrTask).WaitAsync(TimeSpan.FromSeconds(1)); } catch { }
                return new ProcessResult(-1, "", "Timed out.");
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            return new ProcessResult(process.ExitCode, stdout, stderr);
        }
        catch (Exception ex)
        {
            return new ProcessResult(-1, "", ex.Message);
        }
    }
}
