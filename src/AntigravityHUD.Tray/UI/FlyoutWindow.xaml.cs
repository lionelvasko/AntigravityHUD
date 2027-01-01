using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Native;
using AntigravityHUD.Shared.Services;
using AntigravityHUD.Tray.UI.Controls;

namespace AntigravityHUD.Tray.UI;

public partial class FlyoutWindow : Window
{
    private UserSettings _settings;
    private readonly SettingsAndStartupService _storage;
    private CachedState _state;
    private bool _isPinned;
    private bool _isSettingsOpen;
    private bool _isDark = true;
    private bool _suppressControlEvents;
    private bool _isRefreshing;
    private bool _allowClose;
    private readonly DispatcherTimer _toastTimer;
    private readonly DispatcherTimer _trimTimer;
    private DateTimeOffset _lastHideTime = DateTimeOffset.MinValue;
    private DateTimeOffset _lastShowTime = DateTimeOffset.MinValue;

    public event Action? RefreshRequested;
    public event Action? OpenDesktopRequested;
    public event Action? CheckUpdateRequested;
    public event Action? ApplyUpdateRequested;
    public event Action? SettingsChanged;
    public event Action? StartupToggled;

    private string Lang => LocalizationService.NormalizeLanguage(_settings.Language);

    public FlyoutWindow(UserSettings settings, CachedState initialState, SettingsAndStartupService storage)
    {
        _settings = settings;
        _state = initialState;
        _storage = storage;

        InitializeComponent();

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.8) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            ToastBorder.Visibility = Visibility.Collapsed;
        };

        _trimTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        _trimTimer.Tick += (_, _) =>
        {
            _trimTimer.Stop();
            if (!IsVisible) Win32Native.TrimMemory();
        };

        ApplyTheme();
        ApplyLocalization();
        SyncSettingsControls();
        ApplyCompactSizing();
        RenderAll();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        Win32Native.HideFromAltTab(hwnd);
        Win32Native.ApplyFluentBackdrop(hwnd, _isDark);
    }

    public void UpdateState(CachedState state, bool isRefreshing = false)
    {
        _state = state;
        _isRefreshing = isRefreshing;
        RefreshBtn.Opacity = isRefreshing ? 0.45 : 1.0;
        RenderAll();
    }

    public void ApplyExternalSettings(UserSettings latest)
    {
        _settings = latest;
        ApplyLocalization();
        SyncSettingsControls();
        ApplyTheme();
        ApplyCompactSizing();
        RenderAll();
    }

    public void SetRefreshing(bool isRefreshing)
    {
        _isRefreshing = isRefreshing;
        RefreshBtn.Opacity = isRefreshing ? 0.45 : 1.0;
        if (isRefreshing) UpdatedText.Text = LocalizationService.T(Lang, "updated.refreshing");
        else RenderHeaderMeta();
    }

    public void RefreshThemeFromSystem()
    {
        if (_settings.ThemePreference == "System")
        {
            ApplyTheme();
            RenderAll();
        }
    }

    public void SyncStartupCheckbox()
    {
        _suppressControlEvents = true;
        ChkStartup.IsChecked = _storage.IsStartupEnabled();
        _suppressControlEvents = false;
    }

    public void ShowToastPublic(string message) => ShowToast(message);

    public void AllowClose() => _allowClose = true;

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            HideFlyout();
            return;
        }
        base.OnClosing(e);
    }

    public void SetAvailableUpdate(AppUpdateInfo update)
    {
        AppUpdateChipText.Text = $"v{update.LatestVersion} ↓";
        AppUpdateChip.ToolTip = LocalizationService.Tf(Lang, "update.chip_tooltip", update.LatestVersion);
        AppUpdateChip.Visibility = Visibility.Visible;
    }

    public void ToggleFlyout()
    {
        if (IsVisible)
        {
            HideFlyout();
            return;
        }

        if ((DateTimeOffset.UtcNow - _lastHideTime).TotalMilliseconds < 300)
            return;

        ShowFlyout();
    }

    public void ShowFlyout()
    {
        _trimTimer.Stop();
        ApplyTheme();
        ApplyCompactSizing();
        PositionBottomRight();
        RenderAll();

        _lastShowTime = DateTimeOffset.UtcNow;
        Opacity = 0;
        SlideTransform.Y = 12;
        Show();
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero) Win32Native.SetForegroundWindow(hwnd);
        Activate();

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var slide = new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(170))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        BeginAnimation(OpacityProperty, fade);
        SlideTransform.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    public void HideFlyout()
    {
        if (!IsVisible) return;
        _lastHideTime = DateTimeOffset.UtcNow;
        Hide();
        _trimTimer.Stop();
        _trimTimer.Start();
    }

    private void PositionBottomRight()
    {
        var wa = SystemParameters.WorkArea;
        double left = wa.Right - Width - 12;
        double top = wa.Bottom - Height - 12;
        if (left < wa.Left + 8) left = wa.Left + 8;
        if (top < wa.Top + 8) top = wa.Top + 8;
        Left = left;
        Top = top;
    }

    private void ApplyCompactSizing()
    {
        Width = _settings.CompactMode ? 360 : 400;
        Height = _settings.CompactMode ? 450 : 570;
        if (IsVisible) PositionBottomRight();
    }

    private void ApplyTheme()
    {
        _isDark = _settings.ThemePreference switch
        {
            "Light" => false,
            "Dark" => true,
            _ => Win32Native.IsAppsDarkTheme()
        };

        if (_isDark)
        {
            SetBrush("TintBgBrush", "#DC14161A");
            SetBrush("CardBgBrush", "#12FFFFFF");
            SetBrush("CardHoverBgBrush", "#1EFFFFFF");
            SetBrush("CardBorderBrush", "#14FFFFFF");
            SetBrush("SubtleTrackBrush", "#1FFFFFFF");
            SetBrush("FgPrimaryBrush", "#F5F7FA");
            SetBrush("FgSecondaryBrush", "#B0B8C4");
            SetBrush("FgMutedBrush", "#7D8794");
            SetBrush("AccentBrush", "#60A5FA");
            SetBrush("AccentSoftBrush", "#2660A5FA");
            SetBrush("SuccessBrush", "#34D399");
            SetBrush("WarnBrush", "#FBBF24");
            SetBrush("DangerBrush", "#F87171");
            SetBrush("DividerBrush", "#12FFFFFF");
            SetBrush("PillActiveBgBrush", "#2860A5FA");
            SetBrush("PillActiveFgBrush", "#93C5FD");
            SetBrush("InputBgBrush", "#14FFFFFF");
            SetBrush("ChipBgBrush", "#1F60A5FA");
        }
        else
        {
            SetBrush("TintBgBrush", "#EBF5F7FA");
            SetBrush("CardBgBrush", "#C4FFFFFF");
            SetBrush("CardHoverBgBrush", "#E6FFFFFF");
            SetBrush("CardBorderBrush", "#140F172A");
            SetBrush("SubtleTrackBrush", "#180F172A");
            SetBrush("FgPrimaryBrush", "#0F172A");
            SetBrush("FgSecondaryBrush", "#475569");
            SetBrush("FgMutedBrush", "#64748B");
            SetBrush("AccentBrush", "#2563EB");
            SetBrush("AccentSoftBrush", "#1A2563EB");
            SetBrush("SuccessBrush", "#059669");
            SetBrush("WarnBrush", "#D97706");
            SetBrush("DangerBrush", "#DC2626");
            SetBrush("DividerBrush", "#120F172A");
            SetBrush("PillActiveBgBrush", "#1F2563EB");
            SetBrush("PillActiveFgBrush", "#1D4ED8");
            SetBrush("InputBgBrush", "#DDFFFFFF");
            SetBrush("ChipBgBrush", "#182563EB");
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
            Win32Native.ApplyFluentBackdrop(hwnd, _isDark);
    }

    private void SetBrush(string key, string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        Resources[key] = new SolidColorBrush(color);
    }

    private void RenderAll()
    {
        RenderHeaderMeta();
        RenderReleaseChip();
        RenderTabs();
        RenderCollapsedQuotaStrip();
        RenderFooter();

        if (!_isSettingsOpen)
            RenderActiveTabContent();
    }

    private void ApplyLocalization()
    {
        bool prev = _suppressControlEvents;
        _suppressControlEvents = true;
        try
        {
            var l = Lang;
            UpdatedText.Text = LocalizationService.T(l, "updated.loading");
            ToastText.Text = LocalizationService.T(l, "toast.copied");

            OpenDesktopBtn.ToolTip = LocalizationService.T(l, "tooltip.open_desktop");
            RefreshBtn.ToolTip = LocalizationService.T(l, "tooltip.refresh");
            PinBtn.ToolTip = LocalizationService.T(l, _isPinned ? "tooltip.unpin" : "tooltip.pin");
            SettingsBtn.ToolTip = LocalizationService.T(l, "tooltip.settings");
            CloseBtn.ToolTip = LocalizationService.T(l, "tooltip.hide");
            AppUpdateChip.ToolTip = LocalizationService.T(l, "tray.update_install_tip");

            TabQuotasBtn.Content = LocalizationService.T(l, "tab.quotas");
            TabModelsBtn.Content = LocalizationService.T(l, "tab.models");
            TabEffortBtn.Content = LocalizationService.T(l, "tab.effort");
            TabPricingBtn.Content = LocalizationService.T(l, "tab.pricing");

            SearchPlaceholder.Text = LocalizationService.T(l, "models.search_placeholder");

            TxtSettingsTitle.Text = LocalizationService.T(l, "settings.title");
            TxtSettingsVisibleHeader.Text = LocalizationService.T(l, "settings.section_visible");
            ChkGemini.Content = LocalizationService.T(l, "settings.chk_gemini");
            ChkThirdParty.Content = LocalizationService.T(l, "settings.chk_third_party");
            ChkCredits.Content = LocalizationService.T(l, "settings.chk_credits");
            ChkBanner.Content = LocalizationService.T(l, "settings.chk_banner");
            ChkModelsTab.Content = LocalizationService.T(l, "settings.chk_models_tab");
            ChkHideLocked.Content = LocalizationService.T(l, "settings.chk_hide_locked");
            ChkEffortTab.Content = LocalizationService.T(l, "settings.chk_effort_tab");
            ChkPricingTab.Content = LocalizationService.T(l, "settings.chk_pricing_tab");
            ChkModelTokenPrices.Content = LocalizationService.T(l, "settings.chk_model_token_prices");
            ChkCompact.Content = LocalizationService.T(l, "settings.chk_compact");
            ChkRam.Content = LocalizationService.T(l, "settings.chk_ram");

            TxtSettingsSystemHeader.Text = LocalizationService.T(l, "settings.section_system");
            ChkStartup.Content = LocalizationService.T(l, "settings.chk_startup");
            ChkHotkey.Content = LocalizationService.T(l, "settings.chk_hotkey");

            TxtLanguageLabel.Text = LocalizationService.T(l, "settings.lbl_language");
            TxtTraySourceLabel.Text = LocalizationService.T(l, "settings.lbl_tray_source");
            CmbTraySourceAuto.Content = LocalizationService.T(l, "settings.tray_source_auto");
            CmbTraySourceGemini.Content = LocalizationService.T(l, "settings.tray_source_gemini");
            CmbTraySourceClaude.Content = LocalizationService.T(l, "settings.tray_source_claude");
            TxtTrayWindowLabel.Text = LocalizationService.T(l, "settings.lbl_tray_window");
            CmbTrayWindowMin.Content = LocalizationService.T(l, "settings.tray_window_min");
            CmbTrayWindow5h.Content = LocalizationService.T(l, "settings.tray_window_5h");
            CmbTrayWindowWeekly.Content = LocalizationService.T(l, "settings.tray_window_weekly");

            TxtThemeLabel.Text = LocalizationService.T(l, "settings.lbl_theme");
            CmbThemeSystem.Content = LocalizationService.T(l, "settings.theme_system");
            CmbThemeDark.Content = LocalizationService.T(l, "settings.theme_dark");
            CmbThemeLight.Content = LocalizationService.T(l, "settings.theme_light");
            TxtRefreshLabel.Text = LocalizationService.T(l, "settings.lbl_refresh");
            CmbRefresh2.Content = LocalizationService.T(l, "settings.refresh_2m");
            CmbRefresh5.Content = LocalizationService.T(l, "settings.refresh_5m");
            CmbRefresh15.Content = LocalizationService.T(l, "settings.refresh_15m");
            CmbRefresh0.Content = LocalizationService.T(l, "settings.refresh_manual");

            TxtSettingsUpdatesHeader.Text = LocalizationService.T(l, "settings.section_updates");
            ChkAutoUpdateCheck.Content = LocalizationService.T(l, "settings.chk_auto_check_updates");
            ChkAutoInstall.Content = LocalizationService.T(l, "settings.chk_auto_install_updates");
            CheckUpdateBtn.Content = LocalizationService.T(l, "settings.btn_check_update");
            ModifyInstallBtn.Content = LocalizationService.T(l, "settings.btn_modify_install");
            BtnBackFromSettings.Content = LocalizationService.T(l, "settings.btn_back");

            DocsLinkText.Text = LocalizationService.T(l, "btn.docs_short");
        }
        finally
        {
            _suppressControlEvents = prev;
        }
    }

    private void RenderHeaderMeta()
    {
        if (_isRefreshing)
        {
            UpdatedText.Text = LocalizationService.T(Lang, "updated.refreshing");
            return;
        }

        UpdatedText.Text = HudFormatters.FormatRelativeUpdated(
            _state.Usage.FetchedAtUtc,
            _state.Usage.Groups.Count > 0,
            _state.Usage.ErrorMessage,
            lang: Lang);

        var tier = HudFormatters.GetQuotaTier(HudFormatters.GetLowestVisiblePercent(_state, _settings));
        StatusDot.Fill = !string.IsNullOrWhiteSpace(_state.Usage.ErrorMessage)
            ? (Brush)Resources["WarnBrush"]
            : GetTierBrush(tier);
    }

    private void RenderReleaseChip()
    {
        if (!_settings.ShowReleaseBanner)
        {
            ReleaseChip.Visibility = Visibility.Collapsed;
            return;
        }

        string? chipLabel = null;
        if (!string.IsNullOrWhiteSpace(_state.Usage.InstalledCliVersion) &&
            !string.IsNullOrWhiteSpace(_state.Releases.LatestCliVersion) &&
            HudFormatters.IsNewerVersion(_state.Releases.LatestCliVersion, _state.Usage.InstalledCliVersion))
        {
            chipLabel = $"CLI {_state.Releases.LatestCliVersion} ↗";
        }
        else if (!string.IsNullOrWhiteSpace(_state.Releases.LatestModelVersion))
        {
            chipLabel = $"{LocalizationService.T(Lang, "banner.new_prefix")}{_state.Releases.LatestModelVersion} ↗";
        }

        if (string.IsNullOrWhiteSpace(chipLabel))
        {
            ReleaseChip.Visibility = Visibility.Collapsed;
            return;
        }

        ReleaseChipText.Text = chipLabel;
        ReleaseChip.Visibility = Visibility.Visible;
    }

    private void RenderCollapsedQuotaStrip()
    {
        bool show = !_isSettingsOpen && _settings.ActiveTab != "Quotas";
        if (!show)
        {
            CollapsedQuotaStrip.Visibility = Visibility.Collapsed;
            return;
        }

        var l = Lang;
        var parts = new List<string>();
        foreach (var group in HudFormatters.GetVisibleQuotaGroups(_state, _settings))
        {
            var name = HudFormatters.IsGeminiGroup(group) ? "Gemini" : "Claude";
            var pcts = group.Buckets
                .OrderBy(x => x.Window == "5h" ? 0 : 1)
                .Select(b => $"{LocalizationService.T(l, b.Window == "5h" ? "tray.win_5h" : "tray.win_weekly")} {HudFormatters.GetEffectiveRemainingPercent(group, b)}%");
            var joined = string.Join(" · ", pcts);
            if (!string.IsNullOrEmpty(joined))
                parts.Add($"{name}  {joined}");
        }

        if (parts.Count == 0)
        {
            CollapsedQuotaStrip.Visibility = Visibility.Collapsed;
            return;
        }

        CollapsedQuotaText.Text = string.Join("   |   ", parts);
        CollapsedQuotaStrip.Visibility = Visibility.Visible;
    }

    private void RenderTabs()
    {
        var tabs = new List<(Button Btn, string Key, bool Visible)>
        {
            (TabQuotasBtn, "Quotas", true),
            (TabModelsBtn, "Models", _settings.ShowModelsTab),
            (TabEffortBtn, "Effort", _settings.ShowEffortTab),
            (TabPricingBtn, "Pricing", _settings.ShowPricingTab)
        };

        int visibleCount = 0;
        string? firstVisibleKey = null;
        bool activeIsVisible = false;

        foreach (var t in tabs)
        {
            t.Btn.Visibility = t.Visible ? Visibility.Visible : Visibility.Collapsed;
            if (t.Visible)
            {
                visibleCount++;
                firstVisibleKey ??= t.Key;
                if (t.Key == _settings.ActiveTab) activeIsVisible = true;
            }
        }

        if (!activeIsVisible && firstVisibleKey is not null)
            _settings.ActiveTab = firstVisibleKey;

        TabBarBorder.Visibility = visibleCount > 1 && !_isSettingsOpen ? Visibility.Visible : Visibility.Collapsed;

        foreach (var t in tabs)
        {
            bool active = t.Key == _settings.ActiveTab;
            t.Btn.Background = active ? (Brush)Resources["PillActiveBgBrush"] : Brushes.Transparent;
            t.Btn.Foreground = active ? (Brush)Resources["PillActiveFgBrush"] : (Brush)Resources["FgSecondaryBrush"];
        }
    }

    private void RenderActiveTabContent()
    {
        MainContentPanel.Children.Clear();
        ModelSearchBorder.Visibility = _settings.ActiveTab == "Models" ? Visibility.Visible : Visibility.Collapsed;

        switch (_settings.ActiveTab)
        {
            case "Models": RenderModelsTab(); break;
            case "Effort": RenderEffortTab(); break;
            case "Pricing": RenderPricingTab(); break;
            default: RenderQuotasTab(); break;
        }
    }

    private void RenderQuotasTab()
    {
        var l = Lang;
        if (!string.IsNullOrWhiteSpace(_state.Usage.ErrorMessage))
        {
            var errCard = CreateCard(new Thickness(14, 10, 14, 10));
            errCard.BorderBrush = (Brush)Resources["WarnBrush"];
            errCard.BorderThickness = new Thickness(1);
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "⚠ " + LocalizationService.T(l, "quota.cli_warning"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["WarnBrush"]
            });
            sp.Children.Add(new TextBlock
            {
                Text = LocalizationService.LocalizeCliError(_state.Usage.ErrorMessage, l),
                FontSize = 11,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0)
            });
            errCard.Child = sp;
            MainContentPanel.Children.Add(errCard);
        }

        var gauges = ChartDataBuilder.BuildQuotaGauges(_state, _settings, lang: l);
        if (gauges.Count > 0)
        {
            var gaugeGrid = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 0, -4, _settings.CompactMode ? 4 : 8) };
            foreach (var g in gauges)
            {
                var card = CreateCard(new Thickness(10, _settings.CompactMode ? 10 : 12, 10, _settings.CompactMode ? 8 : 10));
                card.Margin = new Thickness(4, 0, 4, 8);

                var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                double size = _settings.CompactMode ? 72 : 84;
                var ring = new RadialQuotaGauge(
                    size: size,
                    thickness: _settings.CompactMode ? 6.5 : 7.5,
                    fraction: g.Fraction,
                    percentLabel: $"{g.Percent}%",
                    subLabel: g.WindowLabel,
                    accentBrush: GetTierBrush(g.Tier),
                    trackBrush: (Brush)Resources["SubtleTrackBrush"],
                    primaryFgBrush: (Brush)Resources["FgPrimaryBrush"],
                    mutedFgBrush: (Brush)Resources["FgMutedBrush"]);
                sp.Children.Add(ring);

                sp.Children.Add(new TextBlock
                {
                    Text = g.GroupTitle,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)Resources["FgPrimaryBrush"],
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 6, 0, 0)
                });
                sp.Children.Add(new TextBlock
                {
                    Text = g.IsBlockedByWeeklyCap
                        ? LocalizationService.T(l, "quota.weekly_cap_reached")
                        : g.HasActiveReset
                            ? LocalizationService.Tf(l, "quota.reset_prefix", g.CountdownShort)
                            : LocalizationService.T(l, "quota.full_label"),
                    FontSize = 10,
                    Foreground = g.IsBlockedByWeeklyCap
                        ? (Brush)Resources["DangerBrush"]
                        : (Brush)Resources["FgMutedBrush"],
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 1, 0, 0)
                });

                card.Child = sp;
                gaugeGrid.Children.Add(card);
            }
            MainContentPanel.Children.Add(gaugeGrid);
        }

        if (_settings.ShowAiCredits)
        {
            var credCard = CreateCard(new Thickness(14, 11, 14, 11));
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel();
            left.Children.Add(new TextBlock
            {
                Text = LocalizationService.T(l, "tray.credits_short"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            });
            left.Children.Add(new TextBlock
            {
                Text = _state.Usage.RemainingCredits.HasValue
                    ? LocalizationService.Tf(l, "tray.credits_available", _state.Usage.RemainingCredits.Value.ToString("0.##", CultureInfo.InvariantCulture))
                    : LocalizationService.T(l, "tray.credits_overage"),
                FontSize = 10.5,
                Foreground = (Brush)Resources["FgMutedBrush"],
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(left, 0);
            grid.Children.Add(left);

            var btn = new Button
            {
                Content = LocalizationService.T(l, "quota.manage_btn"),
                Style = (Style)Resources["PillActionBtnStyle"],
                VerticalAlignment = VerticalAlignment.Center
            };
            var url = string.IsNullOrWhiteSpace(_state.Usage.CreditsUpgradeUri)
                ? "https://one.google.com/ai/credits"
                : _state.Usage.CreditsUpgradeUri;
            btn.Click += (_, _) => OpenUrl(url);
            Grid.SetColumn(btn, 1);
            grid.Children.Add(btn);

            credCard.Child = grid;
            MainContentPanel.Children.Add(credCard);
        }

        if (!_settings.CompactMode)
        {
            var dashCard = CreateCard(new Thickness(14, 10, 14, 10));
            dashCard.Background = (Brush)Resources["AccentSoftBrush"];
            dashCard.BorderBrush = Brushes.Transparent;
            dashCard.Cursor = Cursors.Hand;
            dashCard.MouseLeftButtonUp += (_, _) => OpenDesktopRequested?.Invoke();

            var dg = new Grid();
            dg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = LocalizationService.T(l, "tray.dashboard_title"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["AccentBrush"]
            });
            sp.Children.Add(new TextBlock
            {
                Text = LocalizationService.T(l, "tray.dashboard_sub"),
                FontSize = 10,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                Margin = new Thickness(0, 1, 0, 0)
            });
            dg.Children.Add(sp);

            var arrow = new TextBlock
            {
                Text = "⤢",
                FontSize = 14,
                Foreground = (Brush)Resources["AccentBrush"],
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(arrow, 1);
            dg.Children.Add(arrow);

            dashCard.Child = dg;
            MainContentPanel.Children.Add(dashCard);
        }
    }

    private void RenderModelsTab()
    {
        var l = Lang;
        var query = ModelSearchBox.Text?.Trim() ?? "";
        var list = _state.Catalog
            .Select(m => (Model: m, Guidance: LocalizationService.GetModelGuidance(m, l)));

        if (_settings.HideUnavailableModels)
            list = list.Where(x => x.Model.IsUnlockedOnAccount);

        if (!string.IsNullOrWhiteSpace(query))
        {
            list = list.Where(x =>
                x.Model.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Guidance.Summary.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Guidance.WhenToUse.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Model.SummaryHu.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Model.WhenToUseHu.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Model.Provider.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        var items = list.ToList();
        if (items.Count == 0)
        {
            var empty = CreateCard();
            empty.Child = new TextBlock
            {
                Text = LocalizationService.T(l, "tray.no_match_models"),
                FontSize = 11.5,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                TextWrapping = TextWrapping.Wrap
            };
            MainContentPanel.Children.Add(empty);
            return;
        }

        foreach (var entry in items)
        {
            var m = entry.Model;
            var g = entry.Guidance;
            var card = CreateCard();
            var sp = new StackPanel();

            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleRow.Children.Add(new Ellipse
            {
                Width = 7, Height = 7,
                Fill = m.IsUnlockedOnAccount ? (Brush)Resources["SuccessBrush"] : (Brush)Resources["FgMutedBrush"],
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            titleRow.Children.Add(new TextBlock
            {
                Text = m.Name,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            });
            if (m.IsNewLaunch)
                titleRow.Children.Add(BuildTagBadge(LocalizationService.T(l, "models.badge_new"), "AccentSoftBrush", "AccentBrush"));

            top.Children.Add(titleRow);

            var badgeTxt = !string.IsNullOrWhiteSpace(g.SpeedLabel) ? g.SpeedLabel : m.Provider;
            var speedBadge = BuildTagBadge(badgeTxt, "SubtleTrackBrush", "FgSecondaryBrush");
            Grid.SetColumn(speedBadge, 1);
            top.Children.Add(speedBadge);
            sp.Children.Add(top);

            var metaParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(g.RoleLabel)) metaParts.Add(g.RoleLabel);
            if (!string.IsNullOrWhiteSpace(m.ContextWindow)) metaParts.Add(m.ContextWindow);
            if (metaParts.Count > 0)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = string.Join("  ·  ", metaParts),
                    FontSize = 10.5,
                    Foreground = (Brush)Resources["FgMutedBrush"],
                    Margin = new Thickness(14, 2, 0, 6)
                });
            }

            sp.Children.Add(new TextBlock
            {
                Text = g.WhenToUse,
                FontSize = 11,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });

            if (_settings.ShowTokenPricesOnModelCards && m.InputPricePer1M.HasValue && m.OutputPricePer1M.HasValue)
            {
                var pg = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                pg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                pg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                pg.Children.Add(new TextBlock
                {
                    Text = $"In {HudFormatters.FormatUsd(m.InputPricePer1M.Value)} · Out {HudFormatters.FormatUsd(m.OutputPricePer1M.Value)} / 1M",
                    FontSize = 10,
                    Foreground = (Brush)Resources["FgMutedBrush"],
                    VerticalAlignment = VerticalAlignment.Center
                });

                if (m.RelativeQuotaMultiplier.HasValue)
                {
                    var mb = BuildBurnBadge(m.RelativeQuotaMultiplier.Value);
                    Grid.SetColumn(mb, 1);
                    pg.Children.Add(mb);
                }
                sp.Children.Add(pg);
            }

            var bottom = new Grid();
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var chips = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            foreach (var eff in m.AvailableEfforts.Take(4))
                chips.Children.Add(BuildTagBadge(eff, "SubtleTrackBrush", "FgSecondaryBrush", marginLeft: 0, marginRight: 4));
            bottom.Children.Add(chips);

            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            if (!string.IsNullOrWhiteSpace(m.CliSampleId) && m.IsUnlockedOnAccount)
            {
                var copyBtn = new Button
                {
                    Content = "CLI",
                    ToolTip = LocalizationService.Tf(l, "models.cli_copy_tooltip", m.CliSampleId),
                    Style = (Style)Resources["PillActionBtnStyle"],
                    Margin = new Thickness(0, 0, 4, 0)
                };
                var cmd = $"agy --model {m.CliSampleId}";
                copyBtn.Click += (_, _) => CopyToClipboard(cmd, $"{LocalizationService.T(l, "models.copied_prefix")}{cmd}");
                actions.Children.Add(copyBtn);
            }

            var docsBtn = new Button
            {
                Content = "↗",
                ToolTip = LocalizationService.T(l, "tray.docs_short"),
                Style = (Style)Resources["PillActionBtnStyle"]
            };
            var url = m.DocsUrl;
            docsBtn.Click += (_, _) => OpenUrl(url);
            actions.Children.Add(docsBtn);

            Grid.SetColumn(actions, 1);
            bottom.Children.Add(actions);

            sp.Children.Add(bottom);
            card.Child = sp;
            MainContentPanel.Children.Add(card);
        }
    }

    private void RenderEffortTab()
    {
        var l = Lang;
        foreach (var item in ChartDataBuilder.BuildEffortVisualItems(l))
        {
            var g = item.Guide;
            var card = CreateCard(new Thickness(14, 11, 14, 11));
            var sp = new StackPanel();

            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            top.Children.Add(new TextBlock
            {
                Text = g.TaskTitleHu,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"],
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            var dotsPanel = BuildQuotaDots(item.QuotaCostScore, g.EffortLevel);
            Grid.SetColumn(dotsPanel, 1);
            top.Children.Add(dotsPanel);
            sp.Children.Add(top);

            var bottom = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var recStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            recStack.Children.Add(new TextBlock
            {
                Text = g.RecommendedModel,
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                Foreground = (Brush)Resources["AccentBrush"]
            });
            recStack.Children.Add(new TextBlock
            {
                Text = g.ExamplesHu,
                FontSize = 10,
                Foreground = (Brush)Resources["FgMutedBrush"],
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 8, 0)
            });
            bottom.Children.Add(recStack);

            var copyBtn = new Button
            {
                Content = "CLI ⧉",
                ToolTip = $"{LocalizationService.T(l, "models.copied_prefix")}{g.CliCommand}",
                Style = (Style)Resources["PillActionBtnStyle"],
                VerticalAlignment = VerticalAlignment.Center
            };
            var cmd = g.CliCommand;
            copyBtn.Click += (_, _) => CopyToClipboard(cmd, $"{LocalizationService.T(l, "models.copied_prefix")}{cmd}");
            Grid.SetColumn(copyBtn, 1);
            bottom.Children.Add(copyBtn);

            sp.Children.Add(bottom);
            card.Child = sp;
            MainContentPanel.Children.Add(card);
        }

        MainContentPanel.Children.Add(new TextBlock
        {
            Text = LocalizationService.T(l, "tray.effort_dots_legend"),
            FontSize = 10,
            Foreground = (Brush)Resources["FgMutedBrush"],
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4, 2, 4, 4)
        });
    }

    private StackPanel BuildQuotaDots(int filledCount, string label)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var colorKey = filledCount <= 1 ? "SuccessBrush" : filledCount <= 3 ? "AccentBrush" : filledCount == 4 ? "WarnBrush" : "DangerBrush";
        var activeBrush = (Brush)Resources[colorKey];
        var inactiveBrush = (Brush)Resources["SubtleTrackBrush"];

        for (int i = 1; i <= 5; i++)
        {
            sp.Children.Add(new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = i <= filledCount ? activeBrush : inactiveBrush,
                Margin = new Thickness(0, 0, 2.5, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        sp.Children.Add(new TextBlock
        {
            Text = label.Length > 10 ? label[..10] : label,
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            Foreground = activeBrush,
            Margin = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        return sp;
    }

    private void RenderPricingTab()
    {
        var l = Lang;
        var subBar = new Border
        {
            Padding = new Thickness(3),
            Margin = new Thickness(0, 0, 0, 10),
            CornerRadius = new CornerRadius(9),
            Background = (Brush)Resources["CardBgBrush"]
        };
        var subGrid = new UniformGrid { Columns = 2 };
        subGrid.Children.Add(BuildSubTabButton(LocalizationService.T(l, "tray.pricing_api_tab"), "Models"));
        subGrid.Children.Add(BuildSubTabButton(LocalizationService.T(l, "tray.pricing_plans_tab"), "Plans"));
        subBar.Child = subGrid;
        MainContentPanel.Children.Add(subBar);

        if (_settings.PricingSubTab == "Plans")
            RenderPricingPlansSubTab();
        else
            RenderPricingBenchmarkSubTab();
    }

    private Button BuildSubTabButton(string label, string key)
    {
        bool active = string.Equals(_settings.PricingSubTab, key, StringComparison.OrdinalIgnoreCase);
        var btn = new Button
        {
            Content = label,
            Style = (Style)Resources["SegTabStyle"],
            Height = 25,
            FontSize = 11,
            Background = active ? (Brush)Resources["PillActiveBgBrush"] : Brushes.Transparent,
            Foreground = active ? (Brush)Resources["PillActiveFgBrush"] : (Brush)Resources["FgSecondaryBrush"]
        };
        btn.Click += (_, _) =>
        {
            _settings.PricingSubTab = key;
            _storage.SaveSettings(_settings);
            RenderPricingTab();
        };
        return btn;
    }

    private void RenderPricingBenchmarkSubTab()
    {
        var sortRow = new Grid { Margin = new Thickness(2, 0, 2, 8) };
        sortRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sortRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var srcLabel = _state.PricingFetchedAtUtc.HasValue
            ? LocalizationService.Tf(Lang, "tray.live_openrouter", _state.PricingFetchedAtUtc.Value.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture))
            : LocalizationService.T(Lang, "pricing.ref_api");
        sortRow.Children.Add(new TextBlock
        {
            Text = srcLabel,
            FontSize = 10.5,
            Foreground = (Brush)Resources["FgMutedBrush"],
            VerticalAlignment = VerticalAlignment.Center
        });

        var sortBtns = new StackPanel { Orientation = Orientation.Horizontal };
        sortBtns.Children.Add(BuildSortPill("3:1", "Blended"));
        sortBtns.Children.Add(BuildSortPill(LocalizationService.T(Lang, "pricing.sort_out"), "Output"));
        sortBtns.Children.Add(BuildSortPill(LocalizationService.T(Lang, "pricing.sort_in"), "Input"));
        Grid.SetColumn(sortBtns, 1);
        sortRow.Children.Add(sortBtns);
        MainContentPanel.Children.Add(sortRow);

        var bars = ChartDataBuilder.BuildModelCostBars(_state, _settings, _settings.PricingSortBy, Lang);
        var chartCard = CreateCard(new Thickness(14, 12, 14, 10));
        var stack = new StackPanel();

        foreach (var b in bars)
        {
            var rowSp = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameSp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            nameSp.Children.Add(new TextBlock
            {
                Text = b.ShortName,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            });
            nameSp.Children.Add(BuildBurnBadge(b.Multiplier, marginLeft: 6));
            head.Children.Add(nameSp);

            var valTxt = new TextBlock
            {
                Text = HudFormatters.FormatUsd(b.SelectedMetricPer1M),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            };
            Grid.SetColumn(valTxt, 1);
            head.Children.Add(valTxt);
            rowSp.Children.Add(head);

            rowSp.Children.Add(BuildCostBar(b.NormalizedRatio, b.BurnTier, 6, new Thickness(0, 5, 0, 3)));

            rowSp.Children.Add(new TextBlock
            {
                Text = $"In {HudFormatters.FormatUsd(b.InputPer1M)}  ·  Out {HudFormatters.FormatUsd(b.OutputPer1M)}" +
                       (b.CachePer1M.HasValue ? $"  ·  Cache {HudFormatters.FormatUsd(b.CachePer1M.Value)}" : ""),
                FontSize = 9.5,
                Foreground = (Brush)Resources["FgMutedBrush"]
            });

            stack.Children.Add(rowSp);
        }

        chartCard.Child = stack;
        MainContentPanel.Children.Add(chartCard);
    }

    private Button BuildSortPill(string label, string sortKey)
    {
        bool active = string.Equals(_settings.PricingSortBy, sortKey, StringComparison.OrdinalIgnoreCase);
        var btn = new Button
        {
            Content = label,
            Padding = new Thickness(7, 2, 7, 2),
            Margin = new Thickness(3, 0, 0, 0),
            FontSize = 10,
            FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
            Cursor = Cursors.Hand,
            BorderThickness = new Thickness(0),
            Background = active ? (Brush)Resources["AccentSoftBrush"] : (Brush)Resources["CardBgBrush"],
            Foreground = active ? (Brush)Resources["AccentBrush"] : (Brush)Resources["FgSecondaryBrush"]
        };
        btn.Click += (_, _) =>
        {
            _settings.PricingSortBy = sortKey;
            _storage.SaveSettings(_settings);
            RenderPricingTab();
        };
        return btn;
    }

    private Border BuildBurnBadge(double multiplier, double marginLeft = 6)
    {
        string fgKey = HudFormatters.GetBurnTier(multiplier) switch
        {
            BurnTier.Low => "SuccessBrush",
            BurnTier.Moderate => "WarnBrush",
            _ => "DangerBrush"
        };
        return BuildTagBadge(
            string.Format(CultureInfo.InvariantCulture, "{0:0.0}×", multiplier),
            "SubtleTrackBrush",
            fgKey,
            marginLeft: marginLeft);
    }

    private FrameworkElement BuildCostBar(double ratio, BurnTier tier, double height, Thickness margin)
    {
        double clamped = Math.Clamp(ratio, 0.04, 1.0);
        string colorKey = tier switch
        {
            BurnTier.Low => "SuccessBrush",
            BurnTier.Moderate => "AccentBrush",
            _ => "DangerBrush"
        };

        var track = new Grid { Height = height, Margin = margin };
        track.Children.Add(new Border
        {
            Background = (Brush)Resources["SubtleTrackBrush"],
            CornerRadius = new CornerRadius(height / 2.0)
        });

        var fillGrid = new Grid();
        fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(clamped, GridUnitType.Star) });
        fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1.0 - clamped, 0.0001), GridUnitType.Star) });

        var fill = new Border
        {
            Background = (Brush)Resources[colorKey],
            CornerRadius = new CornerRadius(height / 2.0)
        };
        Grid.SetColumn(fill, 0);
        fillGrid.Children.Add(fill);
        track.Children.Add(fillGrid);
        return track;
    }

    private void RenderPricingPlansSubTab()
    {
        var l = Lang;
        foreach (var p in LocalizationService.BuildLocalizedPlans(_state.Plans, l))
        {
            var card = CreateCard(new Thickness(14, 10, 14, 10));
            if (p.IsHighlighted)
            {
                card.Background = (Brush)Resources["AccentSoftBrush"];
                card.BorderBrush = Brushes.Transparent;
            }

            var sp = new StackPanel();
            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameStack = new StackPanel { Orientation = Orientation.Horizontal };
            nameStack.Children.Add(new TextBlock
            {
                Text = p.Name,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            });
            if (p.IsHighlighted)
                nameStack.Children.Add(BuildTagBadge(LocalizationService.T(l, "pricing.badge_recommended"), "SubtleTrackBrush", "AccentBrush"));
            top.Children.Add(nameStack);

            var price = new TextBlock
            {
                Text = p.PriceUsd,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            };
            Grid.SetColumn(price, 1);
            top.Children.Add(price);
            sp.Children.Add(top);

            sp.Children.Add(new TextBlock
            {
                Text = p.QuotaCycleHu,
                FontSize = 10.5,
                Foreground = (Brush)Resources["AccentBrush"],
                Margin = new Thickness(0, 1, 0, 4)
            });

            foreach (var h in p.HighlightsHu.Take(3))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = "• " + h,
                    FontSize = 10.5,
                    Foreground = (Brush)Resources["FgSecondaryBrush"],
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 1, 0, 0)
                });
            }

            card.Child = sp;
            MainContentPanel.Children.Add(card);
        }
    }

    private void RenderFooter()
    {
        var cliVer = string.IsNullOrWhiteSpace(_state.Usage.InstalledCliVersion)
            ? "–"
            : $"v{_state.Usage.InstalledCliVersion}";
        CliVersionText.Text = $"CLI {cliVer}";

        if (_settings.ShowRamInFooter)
        {
            try
            {
                using var proc = Process.GetCurrentProcess();
                double mb = proc.WorkingSet64 / (1024.0 * 1024.0);
                RamText.Text = $"{mb:0.0} MB";
            }
            catch
            {
                RamText.Text = "";
            }
        }
        else
        {
            RamText.Text = "";
        }
    }

    private Border CreateCard(Thickness? padding = null) => new()
    {
        Margin = new Thickness(0, 0, 0, _settings.CompactMode ? 7 : 9),
        Padding = padding ?? new Thickness(14, _settings.CompactMode ? 9 : 11, 14, _settings.CompactMode ? 9 : 11),
        CornerRadius = new CornerRadius(12),
        Background = (Brush)Resources["CardBgBrush"],
        BorderBrush = (Brush)Resources["CardBorderBrush"],
        BorderThickness = new Thickness(1)
    };

    private Border BuildTagBadge(string text, string bgKey, string fgKey, double marginLeft = 6, double marginRight = 0) => new()
    {
        Background = (Brush)Resources[bgKey],
        CornerRadius = new CornerRadius(5),
        Padding = new Thickness(6, 1.5, 6, 1.5),
        Margin = new Thickness(marginLeft, 0, marginRight, 0),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock
        {
            Text = text,
            FontSize = 9.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)Resources[fgKey]
        }
    };

    private Brush GetTierBrush(QuotaTier tier) => tier switch
    {
        QuotaTier.Healthy => (Brush)Resources["SuccessBrush"],
        QuotaTier.Warning => (Brush)Resources["WarnBrush"],
        QuotaTier.Critical => (Brush)Resources["DangerBrush"],
        _ => (Brush)Resources["AccentBrush"]
    };

    private void SyncSettingsControls()
    {
        _suppressControlEvents = true;
        ChkGemini.IsChecked = _settings.ShowGeminiQuotas;
        ChkThirdParty.IsChecked = _settings.ShowThirdPartyQuotas;
        ChkCredits.IsChecked = _settings.ShowAiCredits;
        ChkBanner.IsChecked = _settings.ShowReleaseBanner;
        ChkModelsTab.IsChecked = _settings.ShowModelsTab;
        ChkHideLocked.IsChecked = _settings.HideUnavailableModels;
        ChkEffortTab.IsChecked = _settings.ShowEffortTab;
        ChkPricingTab.IsChecked = _settings.ShowPricingTab;
        ChkModelTokenPrices.IsChecked = _settings.ShowTokenPricesOnModelCards;
        ChkCompact.IsChecked = _settings.CompactMode;
        ChkRam.IsChecked = _settings.ShowRamInFooter;
        ChkHotkey.IsChecked = _settings.EnableGlobalHotkey;
        ChkStartup.IsChecked = _storage.IsStartupEnabled();
        ChkAutoUpdateCheck.IsChecked = _settings.AutoCheckUpdatesOnStartup;
        ChkAutoInstall.IsChecked = _settings.AutoInstallUpdates;
        ModifyInstallBtn.Visibility = InstallManifestService.FindInstalledSetupExe() is not null
            ? Visibility.Visible
            : Visibility.Collapsed;

        SelectComboByTag(CmbLanguage, LocalizationService.NormalizeLanguage(_settings.Language));
        SelectComboByTag(CmbTraySource, LocalizationService.NormalizeTraySource(_settings.TrayMetricSource));
        SelectComboByTag(CmbTrayWindow, LocalizationService.NormalizeTrayWindow(_settings.TrayMetricWindow));
        SelectComboByTag(CmbTheme, _settings.ThemePreference);
        SelectComboByTag(CmbRefresh, _settings.RefreshIntervalMinutes.ToString());
        _suppressControlEvents = false;
    }

    private static void SelectComboByTag(ComboBox cmb, string tag)
    {
        foreach (ComboBoxItem item in cmb.Items)
        {
            if (string.Equals(item.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
            {
                cmb.SelectedItem = item;
                return;
            }
        }
        if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;
    }

    private void ShowToast(string message)
    {
        ToastText.Text = message;
        ToastBorder.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void CopyToClipboard(string text, string toast)
    {
        try
        {
            Clipboard.SetText(text);
            ShowToast(toast);
        }
        catch { }
    }

    private static void OpenUrl(string url)
    {
        if (!HudFormatters.TryValidateExternalHttpsUrl(url, out var uri))
            return;
        try
        {
            Process.Start(new ProcessStartInfo(uri!.AbsoluteUri) { UseShellExecute = true });
        }
        catch { }
    }

    // Event handlers
    private void Window_Deactivated(object sender, EventArgs e)
    {
        if (!_isPinned && !_isSettingsOpen)
        {
            if ((DateTimeOffset.UtcNow - _lastShowTime).TotalMilliseconds < 300)
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero) Win32Native.SetForegroundWindow(hwnd);
                Activate();
                return;
            }
            HideFlyout();
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (_isSettingsOpen) ToggleSettingsView(false);
            else HideFlyout();
            e.Handled = true;
        }
    }

    private void OpenDesktopBtn_Click(object sender, RoutedEventArgs e) => OpenDesktopRequested?.Invoke();

    private void RefreshBtn_Click(object sender, RoutedEventArgs e) => RefreshRequested?.Invoke();

    private void PinBtn_Click(object sender, RoutedEventArgs e)
    {
        _isPinned = !_isPinned;
        PinBtn.Content = _isPinned ? "\uE840" : "\uE718";
        PinBtn.Foreground = _isPinned ? (Brush)Resources["AccentBrush"] : (Brush)Resources["FgSecondaryBrush"];
        PinBtn.ToolTip = LocalizationService.T(Lang, _isPinned ? "tooltip.unpin" : "tooltip.pin");
    }

    private void SettingsBtn_Click(object sender, RoutedEventArgs e) => ToggleSettingsView(!_isSettingsOpen);

    private void BackFromSettings_Click(object sender, RoutedEventArgs e) => ToggleSettingsView(false);

    private void ToggleSettingsView(bool open)
    {
        _isSettingsOpen = open;
        SettingsPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        TabContentHost.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        SettingsBtn.Foreground = open ? (Brush)Resources["AccentBrush"] : (Brush)Resources["FgSecondaryBrush"];
        if (open) SyncStartupCheckbox();
        RenderTabs();
        RenderCollapsedQuotaStrip();
        if (!open) RenderActiveTabContent();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => HideFlyout();

    private void TabBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string key)
        {
            _settings.ActiveTab = key;
            _storage.SaveSettings(_settings);
            RenderTabs();
            RenderCollapsedQuotaStrip();
            RenderActiveTabContent();
        }
    }

    private void ModelSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(ModelSearchBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
        if (_settings.ActiveTab == "Models")
            RenderModelsTab();
    }

    private void SettingsControl_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressControlEvents) return;

        _settings.ShowGeminiQuotas = ChkGemini.IsChecked == true;
        _settings.ShowThirdPartyQuotas = ChkThirdParty.IsChecked == true;
        _settings.ShowAiCredits = ChkCredits.IsChecked == true;
        _settings.ShowReleaseBanner = ChkBanner.IsChecked == true;
        _settings.ShowModelsTab = ChkModelsTab.IsChecked == true;
        _settings.HideUnavailableModels = ChkHideLocked.IsChecked == true;
        _settings.ShowEffortTab = ChkEffortTab.IsChecked == true;
        _settings.ShowPricingTab = ChkPricingTab.IsChecked == true;
        _settings.ShowTokenPricesOnModelCards = ChkModelTokenPrices.IsChecked == true;
        _settings.CompactMode = ChkCompact.IsChecked == true;
        _settings.ShowRamInFooter = ChkRam.IsChecked == true;
        _settings.EnableGlobalHotkey = ChkHotkey.IsChecked == true;
        _settings.AutoCheckUpdatesOnStartup = ChkAutoUpdateCheck.IsChecked == true;
        _settings.AutoInstallUpdates = ChkAutoInstall.IsChecked == true;

        _storage.SaveSettings(_settings);
        ApplyCompactSizing();
        RenderAll();
        SettingsChanged?.Invoke();
    }

    private void SettingsCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressControlEvents) return;

        bool langChanged = false;
        if (CmbLanguage.SelectedItem is ComboBoxItem lItem && lItem.Tag is string lTag)
        {
            var nextLang = LocalizationService.NormalizeLanguage(lTag);
            langChanged = !string.Equals(_settings.Language, nextLang, StringComparison.Ordinal);
            _settings.Language = nextLang;
        }
        if (CmbTraySource.SelectedItem is ComboBoxItem sItem && sItem.Tag is string sTag)
            _settings.TrayMetricSource = LocalizationService.NormalizeTraySource(sTag);
        if (CmbTrayWindow.SelectedItem is ComboBoxItem wItem && wItem.Tag is string wTag)
            _settings.TrayMetricWindow = LocalizationService.NormalizeTrayWindow(wTag);
        if (CmbTheme.SelectedItem is ComboBoxItem tItem && tItem.Tag is string tTag)
            _settings.ThemePreference = tTag;
        if (CmbRefresh.SelectedItem is ComboBoxItem rItem && int.TryParse(rItem.Tag?.ToString(), out int mins))
            _settings.RefreshIntervalMinutes = mins;

        _storage.SaveSettings(_settings);
        if (langChanged) ApplyLocalization();
        ApplyTheme();
        RenderAll();
        SettingsChanged?.Invoke();
    }

    private void StartupCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressControlEvents) return;
        bool want = ChkStartup.IsChecked == true;
        if (!_storage.SetStartupEnabled(want))
        {
            ShowToast(LocalizationService.T(Lang, "toast.startup_fail"));
            SyncStartupCheckbox();
            return;
        }
        ShowToast(LocalizationService.T(Lang, want ? "toast.startup_on" : "toast.startup_off"));
        StartupToggled?.Invoke();
    }

    private void ReleaseChip_Click(object sender, MouseButtonEventArgs e)
    {
        var url = string.IsNullOrWhiteSpace(_state.Releases.LatestModelUrl)
            ? "https://antigravity.google/docs/changelog"
            : _state.Releases.LatestModelUrl;
        OpenUrl(url);
    }

    private void DocsLink_Click(object sender, MouseButtonEventArgs e) =>
        OpenUrl("https://antigravity.google/docs/models");

    private void AppUpdateChip_Click(object sender, MouseButtonEventArgs e) =>
        ApplyUpdateRequested?.Invoke();

    private void CheckUpdateBtn_Click(object sender, RoutedEventArgs e) =>
        CheckUpdateRequested?.Invoke();

    private void ModifyInstallBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!AppUpdateService.LaunchModifyInstaller())
            ShowToast(LocalizationService.T(Lang, "tray.installer_missing"));
    }
}
