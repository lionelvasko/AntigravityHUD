namespace AntigravityHUD.Shared.Models;

[Flags]
public enum HudFeature
{
    None = 0,
    Tray = 1,
    Desktop = 2,
    Widget = 4,
    All = Tray | Desktop | Widget
}

public sealed class InstallManifest
{
    public string Version { get; set; } = "1.1.0";
    public string InstallDirectory { get; set; } = "";
    public bool TrayInstalled { get; set; }
    public bool DesktopInstalled { get; set; }
    public bool WidgetInstalled { get; set; }
    public bool CreateStartMenuShortcuts { get; set; } = true;
    public bool CreateDesktopShortcut { get; set; } = false;
    public bool StartWithWindows { get; set; } = true;
    public DateTimeOffset InstalledAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public HudFeature GetFeatures()
    {
        var f = HudFeature.None;
        if (TrayInstalled) f |= HudFeature.Tray;
        if (DesktopInstalled) f |= HudFeature.Desktop;
        if (WidgetInstalled) f |= HudFeature.Widget;
        return f;
    }

    public void SetFeatures(HudFeature features)
    {
        TrayInstalled = features.HasFlag(HudFeature.Tray);
        DesktopInstalled = features.HasFlag(HudFeature.Desktop);
        WidgetInstalled = features.HasFlag(HudFeature.Widget);
    }
}

public sealed record FeatureDiff(
    HudFeature ToInstall,
    HudFeature ToRemove,
    HudFeature ToKeep);

public sealed record AppUpdateInfo(
    string CurrentVersion,
    string LatestVersion,
    string DownloadUrl,
    string? Sha256Url,
    string ReleaseNotesUrl,
    string ReleaseName,
    DateTimeOffset? PublishedAtUtc);
