using System.IO;
using System.Security.Cryptography;
using System.Text;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Xunit;

namespace AntigravityHUD.Shared.Tests;

public sealed class AppUpdateServiceTests : IDisposable
{
    private readonly string _tempDir;

    public AppUpdateServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"AntigravityHUD_UpdateTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void ParseReleaseJson_ReturnsInfoForNewerVersionWithSetupAsset()
    {
        const string json = """
            {
              "tag_name": "v1.3.0",
              "name": "Release 1.3.0",
              "html_url": "https://github.com/lionelvasko/AntigravityHUD/releases/tag/v1.3.0",
              "published_at": "2026-12-25T10:00:00Z",
              "assets": [
                { "name": "AntigravityHUD-Setup.exe", "browser_download_url": "https://example.com/AntigravityHUD-Setup.exe" },
                { "name": "AntigravityHUD-Setup.exe.sha256", "browser_download_url": "https://example.com/AntigravityHUD-Setup.exe.sha256" }
              ]
            }
            """;

        var info = AppUpdateService.ParseReleaseJson(json, "1.1.0");
        Assert.NotNull(info);
        Assert.Equal("1.3.0", info!.LatestVersion);
        Assert.Equal("https://example.com/AntigravityHUD-Setup.exe", info.DownloadUrl);
        Assert.Equal("https://example.com/AntigravityHUD-Setup.exe.sha256", info.Sha256Url);
    }

    [Theory]
    [InlineData("v1.1.0", "1.1.0")]
    [InlineData("v1.0.9", "1.1.0")]
    public void ParseReleaseJson_ReturnsNullWhenNotNewer(string tag, string current)
    {
        var json = $$"""
            {
              "tag_name": "{{tag}}",
              "assets": [
                { "name": "AntigravityHUD-Setup.exe", "browser_download_url": "https://example.com/setup.exe" }
              ]
            }
            """;
        Assert.Null(AppUpdateService.ParseReleaseJson(json, current));
    }

    [Fact]
    public void ParseReleaseJson_ReturnsNullWhenSetupAssetMissingOrMalformed()
    {
        const string missingAsset = """{ "tag_name": "v2.0.0", "assets": [ { "name": "other.zip", "browser_download_url": "https://example.com/other.zip" } ] }""";
        Assert.Null(AppUpdateService.ParseReleaseJson(missingAsset, "1.1.0"));
        Assert.Null(AppUpdateService.ParseReleaseJson("{ broken json", "1.1.0"));
    }

    [Fact]
    public void VerifySha256_ValidatesMatchingAndRejectsTamperedHash()
    {
        var file = Path.Combine(_tempDir, "sample.bin");
        var bytes = Encoding.UTF8.GetBytes("AntigravityHUD test binary");
        File.WriteAllBytes(file, bytes);
        var realHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        Assert.True(AppUpdateService.VerifySha256(file, $"{realHash}  AntigravityHUD-Setup.exe"));
        Assert.False(AppUpdateService.VerifySha256(file, new string('0', 64)));
    }

    [Fact]
    public async Task LocalFileFeed_CheckAndDownloadWithSha256_Succeeds()
    {
        var fakeExe = Path.Combine(_tempDir, "AntigravityHUD-Setup.exe");
        var content = Encoding.UTF8.GetBytes("fake-installer-payload");
        await File.WriteAllBytesAsync(fakeExe, content);
        var hash = Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

        var shaFile = fakeExe + ".sha256";
        await File.WriteAllTextAsync(shaFile, $"{hash}  AntigravityHUD-Setup.exe");

        var feedPath = Path.Combine(_tempDir, "latest.json");
        var json = $$"""
            {
              "tag_name": "v9.9.9",
              "name": "Test Release",
              "assets": [
                { "name": "AntigravityHUD-Setup.exe", "browser_download_url": "{{new Uri(fakeExe).AbsoluteUri}}" },
                { "name": "AntigravityHUD-Setup.exe.sha256", "browser_download_url": "{{new Uri(shaFile).AbsoluteUri}}" }
              ]
            }
            """;
        await File.WriteAllTextAsync(feedPath, json);

        var updater = new AppUpdateService();
        var settings = new UserSettings { UpdateFeedUrl = new Uri(feedPath).AbsoluteUri };
        var info = await updater.CheckForUpdateAsync(settings, currentVersionOverride: "1.1.0");

        Assert.NotNull(info);
        var downloaded = await updater.DownloadUpdateInstallerAsync(info!);
        Assert.NotNull(downloaded);
        Assert.True(File.Exists(downloaded));

        // Corrupt hash rejects download
        await File.WriteAllTextAsync(shaFile, new string('a', 64));
        var rejected = await updater.DownloadUpdateInstallerAsync(info!);
        Assert.Null(rejected);
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
