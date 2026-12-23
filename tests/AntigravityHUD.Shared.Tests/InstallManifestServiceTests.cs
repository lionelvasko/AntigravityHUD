using System.IO;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Xunit;

namespace AntigravityHUD.Shared.Tests;

public sealed class InstallManifestServiceTests : IDisposable
{
    private readonly string _tempDir;

    public InstallManifestServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"AntigravityHUD_ManifestTest_{Guid.NewGuid():N}");
    }

    [Fact]
    public void SaveAndLoadManifest_RoundTripsFeaturesAndFlags()
    {
        var manifest = new InstallManifest
        {
            Version = "1.2.3",
            InstallDirectory = _tempDir,
            CreateStartMenuShortcuts = true,
            CreateDesktopShortcut = true,
            StartWithWindows = false
        };
        manifest.SetFeatures(HudFeature.Tray | HudFeature.Widget);

        InstallManifestService.SaveManifest(_tempDir, manifest);
        var loaded = InstallManifestService.LoadManifest(_tempDir);

        Assert.NotNull(loaded);
        Assert.Equal("1.2.3", loaded!.Version);
        Assert.Equal(HudFeature.Tray | HudFeature.Widget, loaded.GetFeatures());
        Assert.True(loaded.TrayInstalled);
        Assert.False(loaded.DesktopInstalled);
        Assert.True(loaded.WidgetInstalled);
        Assert.True(loaded.CreateDesktopShortcut);
        Assert.False(loaded.StartWithWindows);
    }

    [Fact]
    public void ComputeFeatureDiff_IdentifiesInstallRemoveAndKeep()
    {
        var diff = InstallManifestService.ComputeFeatureDiff(
            existing: HudFeature.Tray | HudFeature.Desktop,
            desired: HudFeature.Tray | HudFeature.Widget);

        Assert.Equal(HudFeature.Widget, diff.ToInstall);
        Assert.Equal(HudFeature.Desktop, diff.ToRemove);
        Assert.Equal(HudFeature.Tray, diff.ToKeep);
    }

    [Fact]
    public void ParseAndFormatFeaturesArg_HandlesAllAliases()
    {
        Assert.Equal(HudFeature.All, InstallManifestService.ParseFeaturesArg("all"));
        Assert.Equal(HudFeature.Tray | HudFeature.Desktop, InstallManifestService.ParseFeaturesArg("tray,winui3"));
        Assert.Equal("tray,widget", InstallManifestService.FormatFeaturesArg(HudFeature.Tray | HudFeature.Widget));
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
