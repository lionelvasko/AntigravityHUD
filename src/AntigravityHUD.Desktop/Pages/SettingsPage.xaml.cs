using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AntigravityHUD.Desktop.Pages;

public sealed partial class SettingsPage : Page
{
    private DesktopAppState? _appState;
    private bool _suppress;

    public SettingsPage()
    {
        InitializeComponent();
    }

    public void Bind(DesktopAppState appState)
    {
        _appState = appState;
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (_appState is null) return;
        _suppress = true;

        var s = _appState.Settings;
        var l = _appState.Lang;

        PageTitleText.Text = LocalizationService.T(l, "settings.title");
        PageSubtitleText.Text = LocalizationService.T(l, "settings.subtitle");

        AppearanceEyebrow.Text = LocalizationService.T(l, "settings.section_appearance_desktop");
        LanguageLabel.Text = LocalizationService.T(l, "settings.lbl_language");
        LanguageDesc.Text = LocalizationService.T(l, "settings.desc_language");

        TraySourceLabel.Text = LocalizationService.T(l, "settings.lbl_tray_source");
        TraySourceDesc.Text = LocalizationService.T(l, "settings.desc_tray_source");
        TraySourceAutoItem.Content = LocalizationService.T(l, "settings.tray_source_auto");
        TraySourceGeminiItem.Content = LocalizationService.T(l, "settings.tray_source_gemini");
        TraySourceClaudeItem.Content = LocalizationService.T(l, "settings.tray_source_claude");

        TrayWindowLabel.Text = LocalizationService.T(l, "settings.lbl_tray_window");
        TrayWindowDesc.Text = LocalizationService.T(l, "settings.desc_tray_window");
        TrayWindowMinItem.Content = LocalizationService.T(l, "settings.tray_window_min");
        TrayWindow5hItem.Content = LocalizationService.T(l, "settings.tray_window_5h");
        TrayWindowWeeklyItem.Content = LocalizationService.T(l, "settings.tray_window_weekly");

        ThemeLabel.Text = LocalizationService.T(l, "settings.lbl_theme");
        ThemeDesc.Text = LocalizationService.T(l, "settings.desc_theme");
        ThemeSystemItem.Content = LocalizationService.T(l, "settings.theme_system");
        ThemeDarkItem.Content = LocalizationService.T(l, "settings.theme_dark");
        ThemeLightItem.Content = LocalizationService.T(l, "settings.theme_light");

        RefreshLabel.Text = LocalizationService.T(l, "settings.lbl_refresh");
        RefreshDesc.Text = LocalizationService.T(l, "settings.desc_refresh");
        Refresh2Item.Content = LocalizationService.T(l, "settings.refresh_2m");
        Refresh5Item.Content = LocalizationService.T(l, "settings.refresh_5m");
        Refresh15Item.Content = LocalizationService.T(l, "settings.refresh_15m");
        Refresh0Item.Content = LocalizationService.T(l, "settings.refresh_manual");

        IntegrationEyebrow.Text = LocalizationService.T(l, "settings.section_integration_desktop");
        StartupToggle.Header = LocalizationService.T(l, "settings.chk_startup_desktop");
        HotkeyToggle.Header = LocalizationService.T(l, "settings.chk_hotkey_desktop");

        VisibleEyebrow.Text = LocalizationService.T(l, "settings.section_visible_desktop");
        GeminiToggle.Header = LocalizationService.T(l, "settings.chk_gemini_desktop");
        ThirdPartyToggle.Header = LocalizationService.T(l, "settings.chk_third_party_desktop");
        CreditsToggle.Header = LocalizationService.T(l, "settings.chk_credits_desktop");
        BannerToggle.Header = LocalizationService.T(l, "settings.chk_banner_desktop");
        OnlyUnlockedToggle.Header = LocalizationService.T(l, "settings.chk_hide_locked");

        UpdatesEyebrow.Text = LocalizationService.T(l, "settings.section_updates");
        AutoCheckUpdatesToggle.Header = LocalizationService.T(l, "settings.chk_auto_check_updates");
        AutoInstallUpdatesToggle.Header = LocalizationService.T(l, "settings.chk_auto_install_updates_desktop");
        CheckUpdateBtn.Content = LocalizationService.T(l, "settings.btn_check_update_now");
        ModifyInstallBtn.Content = LocalizationService.T(l, "settings.btn_modify_install");

        DiagnosticsEyebrow.Text = LocalizationService.T(l, "settings.section_diagnostics");
        OpenDataDirBtn.Content = LocalizationService.T(l, "settings.btn_open_datadir");
        FocusTrayBtn.Content = LocalizationService.T(l, "settings.btn_focus_tray");

        SelectComboByTag(LanguageCombo, LocalizationService.NormalizeLanguage(s.Language));
        SelectComboByTag(TraySourceCombo, LocalizationService.NormalizeTraySource(s.TrayMetricSource));
        SelectComboByTag(TrayWindowCombo, LocalizationService.NormalizeTrayWindow(s.TrayMetricWindow));
        SelectComboByTag(ThemeCombo, s.ThemePreference);
        SelectComboByTag(RefreshCombo, s.RefreshIntervalMinutes.ToString());

        StartupToggle.IsOn = _appState.Storage.IsStartupEnabled();
        HotkeyToggle.IsOn = s.EnableGlobalHotkey;
        GeminiToggle.IsOn = s.ShowGeminiQuotas;
        ThirdPartyToggle.IsOn = s.ShowThirdPartyQuotas;
        CreditsToggle.IsOn = s.ShowAiCredits;
        BannerToggle.IsOn = s.ShowReleaseBanner;
        OnlyUnlockedToggle.IsOn = s.HideUnavailableModels;
        AutoCheckUpdatesToggle.IsOn = s.AutoCheckUpdatesOnStartup;
        AutoInstallUpdatesToggle.IsOn = s.AutoInstallUpdates;

        AppVersionText.Text = LocalizationService.Tf(l, "settings.diag_version", AppUpdateService.GetCurrentAppVersion());
        UpdateStatusTextBlock.Text = _appState.UpdateStatusText;
        CheckUpdateBtn.IsEnabled = !_appState.IsCheckingUpdate;
        ModifyInstallBtn.Visibility = InstallManifestService.FindInstalledSetupExe() is not null
            ? Visibility.Visible
            : Visibility.Collapsed;

        DataDirText.Text = LocalizationService.Tf(l, "settings.diag_datadir", _appState.Storage.DataDirectory);
        CliPathText.Text = LocalizationService.Tf(l, "settings.diag_clipath", _appState.Cli.FindAgyExecutable() ?? LocalizationService.T(l, "settings.diag_cli_missing"));
        HistoryCountText.Text = LocalizationService.Tf(l, "settings.diag_history", _appState.History.Points.Count);

        _suppress = false;
    }

    private void Combo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || _appState is null) return;

        if (LanguageCombo.SelectedItem is ComboBoxItem lItem && lItem.Tag is string lang)
            _appState.Settings.Language = LocalizationService.NormalizeLanguage(lang);
        if (TraySourceCombo.SelectedItem is ComboBoxItem sItem && sItem.Tag is string src)
            _appState.Settings.TrayMetricSource = LocalizationService.NormalizeTraySource(src);
        if (TrayWindowCombo.SelectedItem is ComboBoxItem wItem && wItem.Tag is string win)
            _appState.Settings.TrayMetricWindow = LocalizationService.NormalizeTrayWindow(win);
        if (ThemeCombo.SelectedItem is ComboBoxItem tItem && tItem.Tag is string theme)
            _appState.Settings.ThemePreference = theme;
        if (RefreshCombo.SelectedItem is ComboBoxItem rItem && int.TryParse(rItem.Tag?.ToString(), out int mins))
            _appState.Settings.RefreshIntervalMinutes = mins;

        _appState.SaveSettings();
    }

    private void Toggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppress || _appState is null) return;

        _appState.Settings.EnableGlobalHotkey = HotkeyToggle.IsOn;
        _appState.Settings.ShowGeminiQuotas = GeminiToggle.IsOn;
        _appState.Settings.ShowThirdPartyQuotas = ThirdPartyToggle.IsOn;
        _appState.Settings.ShowAiCredits = CreditsToggle.IsOn;
        _appState.Settings.ShowReleaseBanner = BannerToggle.IsOn;
        _appState.Settings.HideUnavailableModels = OnlyUnlockedToggle.IsOn;
        _appState.Settings.AutoCheckUpdatesOnStartup = AutoCheckUpdatesToggle.IsOn;
        _appState.Settings.AutoInstallUpdates = AutoInstallUpdatesToggle.IsOn;

        _appState.SaveSettings();
    }

    private void StartupToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_suppress || _appState is null) return;
        _appState.Storage.SetStartupEnabled(StartupToggle.IsOn);
    }

    private void OpenDataDirBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_appState is null) return;
        DesktopAppState.OpenDirectory(_appState.Storage.DataDirectory);
    }

    private void FocusTrayBtn_Click(object sender, RoutedEventArgs e) =>
        HudStateCoordinator.LaunchOrFocusTray();

    private void CheckUpdateBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_appState is null) return;
        _ = _appState.CheckForUpdatesAsync(manual: true);
    }

    private void ModifyInstallBtn_Click(object sender, RoutedEventArgs e)
    {
        AppUpdateService.LaunchModifyInstaller();
    }

    private static void SelectComboByTag(ComboBox combo, string tag)
    {
        foreach (var item in combo.Items)
        {
            if (item is ComboBoxItem cbi && string.Equals(cbi.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = cbi;
                return;
            }
        }
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }
}
