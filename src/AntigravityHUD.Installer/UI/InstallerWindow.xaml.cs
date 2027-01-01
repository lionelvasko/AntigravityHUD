using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using AntigravityHUD.Installer.Core;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Native;
using AntigravityHUD.Shared.Services;
using Microsoft.Win32;

namespace AntigravityHUD.Installer.UI;

public partial class InstallerWindow : Window
{
    private readonly InstallerLaunchMode _initialMode;
    private readonly string? _payloadOverride;
    private readonly bool _widgetRegisteredExternally;
    private InstallManifest? _existingManifest;
    private InstallManifest? _resultManifest;
    private InstallerLaunchMode _currentMode;
    private bool _finished;
    private bool _busy;

    public InstallerWindow(InstallerLaunchMode mode, string? installedDir, string? payloadOverride)
    {
        _initialMode = mode;
        _currentMode = mode;
        _payloadOverride = payloadOverride;

        InitializeComponent();

        var version = AppUpdateService.GetCurrentAppVersion();
        VersionBadgeText.Text = $"v{version}";

        var resolvedDir = !string.IsNullOrWhiteSpace(installedDir)
            ? installedDir
            : InstallManifestService.GetDefaultInstallDirectory();
        TxtInstallDir.Text = resolvedDir;

        _existingManifest = InstallManifestService.LoadManifest(resolvedDir);
        _widgetRegisteredExternally = InstallerEngine.IsWidgetPackageRegistered();
        ApplyTheme();
        SetupModeUI();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        Win32Native.ApplyFluentBackdrop(hwnd, Win32Native.IsAppsDarkTheme());
    }

    private void ApplyTheme()
    {
        bool isDark = Win32Native.IsAppsDarkTheme();
        if (!isDark)
        {
            SetBrush("TintBgBrush", "#EEF5F7FA");
            SetBrush("CardBgBrush", "#CCFFFFFF");
            SetBrush("CardHoverBgBrush", "#E8FFFFFF");
            SetBrush("CardBorderBrush", "#160F172A");
            SetBrush("SubtleTrackBrush", "#180F172A");
            SetBrush("FgPrimaryBrush", "#0F172A");
            SetBrush("FgSecondaryBrush", "#475569");
            SetBrush("FgMutedBrush", "#64748B");
            SetBrush("AccentBrush", "#2563EB");
            SetBrush("AccentSoftBrush", "#1A2563EB");
            SetBrush("SuccessBrush", "#059669");
            SetBrush("WarnBrush", "#D97706");
            SetBrush("DangerSoftBrush", "#1AEF4444");
        }
    }

    private void SetBrush(string key, string hex) =>
        Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

    private void SetupModeUI()
    {
        SelectView.Visibility = Visibility.Collapsed;
        UninstallView.Visibility = Visibility.Collapsed;
        ProgressView.Visibility = Visibility.Collapsed;
        ResultView.Visibility = Visibility.Collapsed;

        if (_currentMode == InstallerLaunchMode.Uninstall)
        {
            SubtitleText.Text = "Remove installed modules and Windows entries";
            UninstallInfoText.Text = $"Folder: {TxtInstallDir.Text}\nInstalled components, shortcuts, startup entry, and Widget registration will be removed.";
            UninstallView.Visibility = Visibility.Visible;
            LeftActionBtn.Visibility = Visibility.Collapsed;
            PrimaryActionBtn.Content = "Uninstall";
            PrimaryActionBtn.Background = (Brush)Resources["DangerBrush"];
            PrimaryActionBtn.IsEnabled = true;
            return;
        }

        SelectView.Visibility = Visibility.Visible;
        PrimaryActionBtn.Background = (Brush)Resources["AccentSolidBrush"];

        if (_currentMode == InstallerLaunchMode.Modify && _existingManifest is not null)
        {
            SubtitleText.Text = "Modify or update installed components";
            ChkTray.IsChecked = _existingManifest.TrayInstalled;
            ChkDesktop.IsChecked = _existingManifest.DesktopInstalled;
            ChkWidget.IsChecked = _existingManifest.WidgetInstalled || _widgetRegisteredExternally;
            ChkStartMenu.IsChecked = _existingManifest.CreateStartMenuShortcuts;
            ChkDesktopShortcut.IsChecked = _existingManifest.CreateDesktopShortcut;
            ChkStartup.IsChecked = _existingManifest.StartWithWindows;
            TxtInstallDir.IsEnabled = false;
            BrowseBtn.IsEnabled = false;
            LeftActionBtn.Content = "Uninstall...";
            LeftActionBtn.Visibility = Visibility.Visible;
            PrimaryActionBtn.Content = "Apply Changes";
        }
        else
        {
            SubtitleText.Text = "Select components to install (1, 2, or all three)";
            ChkWidget.IsChecked = _widgetRegisteredExternally;
            TxtInstallDir.IsEnabled = true;
            BrowseBtn.IsEnabled = true;
            LeftActionBtn.Visibility = Visibility.Collapsed;
            PrimaryActionBtn.Content = "Install";
        }

        RefreshFeatureStatusBadges();
    }

    private void RefreshFeatureStatusBadges()
    {
        var selected = GetSelectedFeatures();
        PrimaryActionBtn.IsEnabled = selected != HudFeature.None;

        var existing = _existingManifest?.GetFeatures() ?? HudFeature.None;
        bool isModify = _currentMode == InstallerLaunchMode.Modify && _existingManifest is not null;

        UpdateBadge(TrayStatusBadge, TrayStatusText, isModify, existing.HasFlag(HudFeature.Tray), selected.HasFlag(HudFeature.Tray));
        UpdateBadge(DesktopStatusBadge, DesktopStatusText, isModify, existing.HasFlag(HudFeature.Desktop), selected.HasFlag(HudFeature.Desktop));
        UpdateBadge(WidgetStatusBadge, WidgetStatusText, isModify, existing.HasFlag(HudFeature.Widget) || _widgetRegisteredExternally, selected.HasFlag(HudFeature.Widget));
    }

    private void UpdateBadge(Border badge, TextBlock txt, bool isModify, bool isInstalled, bool isSelected)
    {
        if (!isModify)
        {
            badge.Visibility = Visibility.Collapsed;
            return;
        }

        if (isInstalled && isSelected)
        {
            txt.Text = "Installed";
            txt.Foreground = (Brush)Resources["SuccessBrush"];
            badge.Visibility = Visibility.Visible;
        }
        else if (!isInstalled && isSelected)
        {
            txt.Text = "Add";
            txt.Foreground = (Brush)Resources["AccentBrush"];
            badge.Visibility = Visibility.Visible;
        }
        else if (isInstalled && !isSelected)
        {
            txt.Text = "Remove";
            txt.Foreground = (Brush)Resources["DangerBrush"];
            badge.Visibility = Visibility.Visible;
        }
        else
        {
            badge.Visibility = Visibility.Collapsed;
        }
    }

    private HudFeature GetSelectedFeatures()
    {
        var f = HudFeature.None;
        if (ChkTray.IsChecked == true) f |= HudFeature.Tray;
        if (ChkDesktop.IsChecked == true) f |= HudFeature.Desktop;
        if (ChkWidget.IsChecked == true) f |= HudFeature.Widget;
        return f;
    }

    private void FeatureToggle_Click(object sender, RoutedEventArgs e) => RefreshFeatureStatusBadges();

    private void BrowseBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog
        {
            Title = "Choose install folder",
            InitialDirectory = Directory.Exists(TxtInstallDir.Text)
                ? TxtInstallDir.Text
                : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };
        if (dlg.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dlg.FolderName))
        {
            var chosen = dlg.FolderName;
            if (!chosen.EndsWith("AntigravityHUD", StringComparison.OrdinalIgnoreCase))
                chosen = Path.Combine(chosen, "AntigravityHUD");
            TxtInstallDir.Text = chosen;
        }
    }

    private void LeftActionBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _currentMode = InstallerLaunchMode.Uninstall;
        SetupModeUI();
    }

    private async void PrimaryActionBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_finished)
        {
            if (_resultManifest is not null && ChkLaunchAfter.Visibility == Visibility.Visible && ChkLaunchAfter.IsChecked == true)
                InstallerEngine.LaunchInstalledApps(_resultManifest);
            Close();
            return;
        }

        if (_busy) return;
        _busy = true;
        LeftActionBtn.IsEnabled = false;
        CancelBtn.IsEnabled = false;
        PrimaryActionBtn.IsEnabled = false;

        SelectView.Visibility = Visibility.Collapsed;
        UninstallView.Visibility = Visibility.Collapsed;
        ProgressView.Visibility = Visibility.Visible;

        var progress = new Progress<(int Percent, string Status)>(p =>
        {
            ActionProgressBar.Value = p.Percent;
            ProgressPercentText.Text = $"{p.Percent}%";
            ProgressStatusText.Text = p.Status;
        });

        InstallResult result;
        if (_currentMode == InstallerLaunchMode.Uninstall)
        {
            ProgressTitleText.Text = "Uninstalling...";
            result = await InstallerEngine.ExecuteUninstallAsync(new UninstallOptions(
                InstallDirectory: TxtInstallDir.Text,
                DeleteUserData: ChkDeleteUserData.IsChecked == true,
                ScheduleSelfDelete: true), progress);
        }
        else
        {
            ProgressTitleText.Text = _currentMode == InstallerLaunchMode.Modify
                ? "Applying changes..."
                : "Installing...";

            result = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
                InstallDirectory: TxtInstallDir.Text,
                Features: GetSelectedFeatures(),
                CreateStartMenuShortcuts: ChkStartMenu.IsChecked == true,
                CreateDesktopShortcut: ChkDesktopShortcut.IsChecked == true,
                StartWithWindows: ChkStartup.IsChecked == true,
                PayloadZipPathOverride: _payloadOverride), progress);
        }

        _busy = false;
        _finished = true;
        _resultManifest = result.Manifest;

        ProgressView.Visibility = Visibility.Collapsed;
        ResultView.Visibility = Visibility.Visible;

        ResultTitleText.Text = result.Success ? "All done!" : "Something went wrong";
        ResultTitleText.Foreground = result.Success ? (Brush)Resources["SuccessBrush"] : (Brush)Resources["DangerBrush"];
        ResultMessageText.Text = result.Message;

        if (result.Warnings.Count > 0)
        {
            WarningsText.Text = string.Join("\n", result.Warnings);
            WarningsBox.Visibility = Visibility.Visible;
        }
        else
        {
            WarningsBox.Visibility = Visibility.Collapsed;
        }

        bool canLaunch = result.Success && result.Manifest is not null && (result.Manifest.TrayInstalled || result.Manifest.DesktopInstalled);
        ChkLaunchAfter.Visibility = canLaunch ? Visibility.Visible : Visibility.Collapsed;
        ChkLaunchAfter.IsChecked = canLaunch;

        CancelBtn.Visibility = Visibility.Collapsed;
        LeftActionBtn.Visibility = Visibility.Collapsed;
        PrimaryActionBtn.Background = (Brush)Resources["AccentSolidBrush"];
        PrimaryActionBtn.Content = "Finish";
        PrimaryActionBtn.IsEnabled = true;
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_busy) Close();
    }
}
