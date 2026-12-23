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

        AppVersionText.Text = $"Telepített verzió: v{AppUpdateService.GetCurrentAppVersion()}";
        UpdateStatusTextBlock.Text = _appState.UpdateStatusText;
        CheckUpdateBtn.IsEnabled = !_appState.IsCheckingUpdate;
        ModifyInstallBtn.Visibility = InstallManifestService.FindInstalledSetupExe() is not null
            ? Visibility.Visible
            : Visibility.Collapsed;

        DataDirText.Text = $"Közös adatmappa: {_appState.Storage.DataDirectory}";
        CliPathText.Text = $"agy CLI: {_appState.Cli.FindAgyExecutable() ?? "nem található"}";
        HistoryCountText.Text = $"Rögzített előzménypontok (7 napos history.json): {_appState.History.Points.Count}";

        _suppress = false;
    }

    private void Combo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || _appState is null) return;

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
        DesktopAppState.OpenUrl(_appState.Storage.DataDirectory);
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
