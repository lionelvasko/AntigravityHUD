using System.IO;
using System.IO.Compression;
using AntigravityHUD.Installer.Core;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Native;
using AntigravityHUD.Shared.Services;
using Xunit;

namespace AntigravityHUD.Shared.Tests;

public sealed class InstallerEngineTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _installDir;
    private readonly string _payloadZip;

    public InstallerEngineTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"AntigravityHUD_EngineTest_{Guid.NewGuid():N}");
        _installDir = Path.Combine(_tempRoot, "AntigravityHUD");
        _payloadZip = Path.Combine(_tempRoot, "payload.zip");
        Directory.CreateDirectory(_tempRoot);
        CreateSyntheticPayload(_payloadZip);
    }

    [Fact]
    public async Task FullLifecycle_InstallModifyUpdateUninstall_WorksCleanly()
    {
        // 1. Fresh install: Tray + Desktop
        var install = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
            InstallDirectory: _installDir,
            Features: HudFeature.Tray | HudFeature.Desktop,
            PayloadZipPathOverride: _payloadZip,
            SandboxMode: true,
            AppVersion: "1.1.0"));

        Assert.True(install.Success, install.Message);
        Assert.True(File.Exists(Path.Combine(_installDir, "tray", "AntigravityHUD.exe")));
        Assert.True(File.Exists(Path.Combine(_installDir, "desktop", "AntigravityHUD.Desktop.exe")));
        Assert.False(Directory.Exists(Path.Combine(_installDir, "widget")));

        // 2. Modify: remove Desktop, add Widget, keep Tray
        var modify = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
            InstallDirectory: _installDir,
            Features: HudFeature.Tray | HudFeature.Widget,
            PayloadZipPathOverride: _payloadZip,
            SandboxMode: true,
            AppVersion: "1.1.0"));

        Assert.True(modify.Success, modify.Message);
        Assert.True(File.Exists(Path.Combine(_installDir, "tray", "AntigravityHUD.exe")));
        Assert.False(Directory.Exists(Path.Combine(_installDir, "desktop")));
        Assert.True(File.Exists(Path.Combine(_installDir, "widget", "AntigravityHUD.WidgetProvider.exe")));

        // 3. Silent update preserving existing features from manifest
        var existing = InstallManifestService.LoadManifest(_installDir);
        Assert.NotNull(existing);
        var update = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
            InstallDirectory: _installDir,
            Features: existing!.GetFeatures(),
            PayloadZipPathOverride: _payloadZip,
            SandboxMode: true,
            AppVersion: "1.2.0"));

        Assert.True(update.Success, update.Message);
        var afterUpdate = InstallManifestService.LoadManifest(_installDir);
        Assert.Equal("1.2.0", afterUpdate!.Version);
        Assert.Equal(HudFeature.Tray | HudFeature.Widget, afterUpdate.GetFeatures());

        // 4. Uninstall
        var uninst = await InstallerEngine.ExecuteUninstallAsync(new UninstallOptions(
            InstallDirectory: _installDir,
            DeleteUserData: false,
            SandboxMode: true,
            ScheduleSelfDelete: false));

        Assert.True(uninst.Success, uninst.Message);
        Assert.False(Directory.Exists(Path.Combine(_installDir, "tray")));
        Assert.False(Directory.Exists(Path.Combine(_installDir, "widget")));
        Assert.False(File.Exists(Path.Combine(_installDir, InstallManifestService.ManifestFileName)));
    }

    [Fact]
    public async Task Install_RejectsEmptyFeatureSelection()
    {
        var res = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
            InstallDirectory: _installDir,
            Features: HudFeature.None,
            PayloadZipPathOverride: _payloadZip,
            SandboxMode: true));

        Assert.False(res.Success);
    }

    [Fact]
    public void ShellShortcutHelper_CreatesValidLnkFile()
    {
        var targetPath = Path.Combine(_tempRoot, "dummy-app.exe");
        File.WriteAllText(targetPath, "placeholder");
        var shortcutPath = Path.Combine(_tempRoot, "shortcuts", "Dummy App.lnk");

        var ok = ShellShortcutHelper.CreateShortcut(
            shortcutPath,
            targetPath,
            arguments: "--minimized",
            workingDirectory: null,
            description: "Antigravity HUD shortcut test",
            iconPath: targetPath,
            out var error);

        Assert.True(ok, error);
        Assert.True(File.Exists(shortcutPath));
        Assert.True(new FileInfo(shortcutPath).Length > 0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryEnsureTrayIconPromoted_ReturnsFalseForEmptyPath(string? exePath)
    {
        Assert.False(Win32Native.TryEnsureTrayIconPromoted(exePath));
    }

    [Fact]
    public async Task Install_RejectsZipSlipPayload()
    {
        var maliciousZip = Path.Combine(_tempRoot, "zipslip.zip");
        using (var fs = File.Create(maliciousZip))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            AddEntry(zip, "tray/../../escape.txt", "evil");
        }

        var res = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
            InstallDirectory: _installDir,
            Features: HudFeature.Tray,
            PayloadZipPathOverride: maliciousZip,
            SandboxMode: true));

        Assert.False(res.Success);
        Assert.False(File.Exists(Path.Combine(_tempRoot, "escape.txt")));
    }

    [Fact]
    public async Task Install_RejectsArchiveWithTooManyEntries()
    {
        var manyZip = Path.Combine(_tempRoot, "many.zip");
        using (var fs = File.Create(manyZip))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            for (int i = 0; i < 5001; i++)
            {
                AddEntry(zip, $"tray/f{i}.txt", "x");
            }
        }

        var res = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
            InstallDirectory: _installDir,
            Features: HudFeature.Tray,
            PayloadZipPathOverride: manyZip,
            SandboxMode: true));

        Assert.False(res.Success);
        Assert.Contains("too many entries", res.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BuildWidgetPowerShellScript_Register_RestartsWidgetServiceAndForcesReRegister()
    {
        var script = InstallerEngine.BuildWidgetPowerShellScript("register");

        Assert.Contains("$ProgressPreference='SilentlyContinue'", script, StringComparison.Ordinal);
        Assert.Contains("AntigravityHUD.WidgetProvider", script, StringComparison.Ordinal);
        Assert.Contains("Widgets", script, StringComparison.Ordinal);
        Assert.Contains("WidgetService", script, StringComparison.Ordinal);
        Assert.Contains("Remove-AppxPackage", script, StringComparison.Ordinal);
        Assert.Contains("-ForceApplicationShutdown", script, StringComparison.Ordinal);
        Assert.Contains("-ForceUpdateFromAnyVersion", script, StringComparison.Ordinal);
        Assert.Contains("Get-AppxPackage -Name $env:AGY_WIDGET_PKG", script, StringComparison.Ordinal);
        Assert.Contains("Widget package was not found after Add-AppxPackage -Register.", script, StringComparison.Ordinal);
        Assert.DoesNotContain("\"", script, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildWidgetPowerShellScript_Unregister_StopsWidgetServiceAndRemovesAllMatches()
    {
        var script = InstallerEngine.BuildWidgetPowerShellScript("unregister");

        Assert.Contains("$ProgressPreference='SilentlyContinue'", script, StringComparison.Ordinal);
        Assert.Contains("AntigravityHUD.WidgetProvider", script, StringComparison.Ordinal);
        Assert.Contains("Widgets", script, StringComparison.Ordinal);
        Assert.Contains("WidgetService", script, StringComparison.Ordinal);
        Assert.Contains("foreach ($pkg in $existing)", script, StringComparison.Ordinal);
        Assert.Contains("Remove-AppxPackage", script, StringComparison.Ordinal);
        Assert.DoesNotContain("Add-AppxPackage", script, StringComparison.Ordinal);
        Assert.DoesNotContain("\"", script, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatWidgetRegistrationWarning_PreservesDeveloperModeAndGenericDetails()
    {
        var devModeWarning = InstallerEngine.FormatWidgetRegistrationWarning(
            "Add-AppxPackage : Deployment failed with HRESULT: 0x80073CFF,\r\nEnable Developer Mode.");
        Assert.Contains("requires Developer Mode", devModeWarning, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("0x80073CFF", devModeWarning, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\n", devModeWarning, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", devModeWarning, StringComparison.Ordinal);

        var genericWarning = InstallerEngine.FormatWidgetRegistrationWarning(
            "Deployment failed\n  with HRESULT: 0x80073D02   locked files.");
        Assert.Contains("failed", genericWarning, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("0x80073D02 locked files.", genericWarning, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IsWidgetPackageRegisteredFromNames_MatchesOnlyExactPackagePrefixWithUnderscore()
    {
        var positive = new[]
        {
            "Microsoft.WidgetsPlatformRuntime_1.6.1.0_x64__8wekyb3d8bbwe",
            "lionelvasko.antigravityhud.widget_1.3.0.0_x64__abc123"
        };
        Assert.True(InstallerEngine.IsWidgetPackageRegisteredFromNames(positive));

        var unrelated = new[]
        {
            "Microsoft.WidgetsPlatformRuntime_1.6.1.0_x64__8wekyb3d8bbwe",
            "LionelVasko.AntigravityHUD.WidgetOther_1.3.0.0_x64__abc123",
            "LionelVasko.AntigravityHUD.Widget"
        };
        Assert.False(InstallerEngine.IsWidgetPackageRegisteredFromNames(unrelated));
    }

    private static void CreateSyntheticPayload(string zipPath)
    {
        using var fs = File.Create(zipPath);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);
        AddEntry(zip, "tray/AntigravityHUD.exe", "tray-bin");
        AddEntry(zip, "desktop/AntigravityHUD.Desktop.exe", "desktop-bin");
        AddEntry(zip, "widget/AntigravityHUD.WidgetProvider.exe", "widget-bin");
        AddEntry(zip, "widget/AppxManifest.xml", "<Package />");
    }

    private static void AddEntry(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path);
        using var writer = new StreamWriter(entry.Open());
        writer.Write(content);
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_tempRoot)) Directory.Delete(_tempRoot, recursive: true); } catch { }
    }
}
