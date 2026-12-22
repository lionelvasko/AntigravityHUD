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
using AntigravityHUD.Models;
using AntigravityHUD.Native;
using AntigravityHUD.Services;

namespace AntigravityHUD.UI;

public partial class FlyoutWindow : Window
{
    private readonly UserSettings _settings;
    private readonly SettingsAndStartupService _storage;
    private CachedState _state;
    private bool _isPinned;
    private bool _isSettingsOpen;
    private bool _isDark = true;
    private bool _suppressControlEvents;
    private bool _isRefreshing;
    private readonly DispatcherTimer _toastTimer;
    private readonly DispatcherTimer _trimTimer;
    private DateTimeOffset _lastHideTime = DateTimeOffset.MinValue;
    private DateTimeOffset _lastShowTime = DateTimeOffset.MinValue;

    public event Action? RefreshRequested;
    public event Action? SettingsChanged;
    public event Action? StartupToggled;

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
        RefreshBtn.Opacity = isRefreshing ? 0.55 : 1.0;
        RenderAll();
    }

    public void SetRefreshing(bool isRefreshing)
    {
        _isRefreshing = isRefreshing;
        RefreshBtn.Opacity = isRefreshing ? 0.55 : 1.0;
        if (isRefreshing) UpdatedText.Text = "Frissítés folyamatban...";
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

    public void ToggleFlyout()
    {
        if (IsVisible)
        {
            HideFlyout();
            return;
        }

        // Prevent immediate reopen when user clicks tray icon to dismiss deactivated window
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
        SlideTransform.Y = 14;
        Show();
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero) Win32Native.SetForegroundWindow(hwnd);
        Activate();

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var slide = new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(160))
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
        Width = _settings.CompactMode ? 350 : 395;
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
            SetBrush("TintBgBrush", "#CC18181B");
            SetBrush("CardBgBrush", "#6627272A");
            SetBrush("CardHoverBgBrush", "#993F3F46");
            SetBrush("CardBorderBrush", "#2BFFFFFF");
            SetBrush("SubtleTrackBrush", "#33FFFFFF");
            SetBrush("FgPrimaryBrush", "#F4F4F5");
            SetBrush("FgSecondaryBrush", "#B4B4BC");
            SetBrush("FgMutedBrush", "#82828C");
            SetBrush("AccentBrush", "#60A5FA");
            SetBrush("AccentSoftBrush", "#333B82F6");
            SetBrush("DividerBrush", "#1FFFFFFF");
            SetBrush("PillActiveBgBrush", "#2563EB");
            SetBrush("PillActiveFgBrush", "#FFFFFF");
            SetBrush("InputBgBrush", "#6618181B");
            SetBrush("BannerBgBrush", "#293B82F6");
            SetBrush("BannerBorderBrush", "#553B82F6");
        }
        else
        {
            SetBrush("TintBgBrush", "#D8F8FAFC");
            SetBrush("CardBgBrush", "#99FFFFFF");
            SetBrush("CardHoverBgBrush", "#CCFFFFFF");
            SetBrush("CardBorderBrush", "#1E0F172A");
            SetBrush("SubtleTrackBrush", "#1F0F172A");
            SetBrush("FgPrimaryBrush", "#0F172A");
            SetBrush("FgSecondaryBrush", "#475569");
            SetBrush("FgMutedBrush", "#64748B");
            SetBrush("AccentBrush", "#2563EB");
            SetBrush("AccentSoftBrush", "#1A2563EB");
            SetBrush("DividerBrush", "#1A0F172A");
            SetBrush("PillActiveBgBrush", "#2563EB");
            SetBrush("PillActiveFgBrush", "#FFFFFF");
            SetBrush("InputBgBrush", "#CCFFFFFF");
            SetBrush("BannerBgBrush", "#182563EB");
            SetBrush("BannerBorderBrush", "#442563EB");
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
        RenderReleaseBanner();
        RenderCompactStrip();
        RenderTabs();
        RenderFooter();

        if (!_isSettingsOpen)
            RenderActiveTabContent();
    }

    private void RenderHeaderMeta()
    {
        if (_isRefreshing)
        {
            UpdatedText.Text = "Frissítés folyamatban...";
            return;
        }

        if (!string.IsNullOrWhiteSpace(_state.Usage.ErrorMessage))
        {
            UpdatedText.Text = "Figyelem: CLI hiba";
            StatusDot.Fill = (Brush)Resources["WarnBrush"];
            return;
        }

        var elapsed = DateTimeOffset.UtcNow - _state.Usage.FetchedAtUtc;
        if (_state.Usage.Groups.Count == 0)
        {
            UpdatedText.Text = "Várakozás az adatokra...";
            StatusDot.Fill = (Brush)Resources["AccentBrush"];
        }
        else if (elapsed.TotalSeconds < 60)
        {
            UpdatedText.Text = "Frissítve: épp most";
        }
        else if (elapsed.TotalHours < 1)
        {
            UpdatedText.Text = $"Frissítve: {(int)elapsed.TotalMinutes} perce";
        }
        else
        {
            UpdatedText.Text = $"Frissítve: {_state.Usage.FetchedAtUtc.ToLocalTime():HH:mm}";
        }

        int? lowest = GetLowestVisiblePercent();
        StatusDot.Fill = GetQuotaBrush(lowest);
    }

    private void RenderReleaseBanner()
    {
        if (!_settings.ShowReleaseBanner)
        {
            ReleaseBanner.Visibility = Visibility.Collapsed;
            return;
        }

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(_state.Releases.LatestModelVersion))
        {
            var datePart = string.IsNullOrWhiteSpace(_state.Releases.LatestModelDate)
                ? ""
                : $" ({_state.Releases.LatestModelDate})";
            parts.Add($"Új: {_state.Releases.LatestModelVersion}{datePart}");
        }

        if (!string.IsNullOrWhiteSpace(_state.Usage.InstalledCliVersion) &&
            !string.IsNullOrWhiteSpace(_state.Releases.LatestCliVersion) &&
            IsNewerVersion(_state.Releases.LatestCliVersion, _state.Usage.InstalledCliVersion))
        {
            parts.Add($"CLI: {_state.Usage.InstalledCliVersion} → {_state.Releases.LatestCliVersion}");
        }

        if (parts.Count == 0)
        {
            ReleaseBanner.Visibility = Visibility.Collapsed;
            return;
        }

        ReleaseBannerText.Text = string.Join("  •  ", parts);
        ReleaseBanner.Visibility = Visibility.Visible;
    }

    private void RenderCompactStrip()
    {
        CompactStripPanel.Children.Clear();
        var visibleGroups = GetVisibleQuotaGroups();
        if (visibleGroups.Count == 0)
        {
            CompactStripCard.Visibility = Visibility.Collapsed;
            return;
        }

        CompactStripCard.Visibility = Visibility.Visible;

        bool first = true;
        foreach (var group in visibleGroups)
        {
            if (!first)
            {
                CompactStripPanel.Children.Add(new Border
                {
                    Height = 1,
                    Margin = new Thickness(0, 6, 0, 6),
                    Background = (Brush)Resources["DividerBrush"]
                });
            }
            first = false;

            var shortTitle = group.Name.Contains("Gemini", StringComparison.OrdinalIgnoreCase)
                ? "Gemini"
                : group.Name.Contains("Claude", StringComparison.OrdinalIgnoreCase)
                    ? "Claude / 3P"
                    : group.Name;

            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var label = new TextBlock
            {
                Text = shortTitle,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"],
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(label, 0);
            row.Children.Add(label);

            var barsGrid = new UniformGrid { Rows = 1 };
            foreach (var b in group.Buckets.OrderBy(x => x.Window == "5h" ? 0 : 1))
            {
                barsGrid.Children.Add(BuildMiniBucketBar(b));
            }
            Grid.SetColumn(barsGrid, 1);
            row.Children.Add(barsGrid);

            CompactStripPanel.Children.Add(row);
        }
    }

    private FrameworkElement BuildMiniBucketBar(QuotaBucket b)
    {
        var panel = new StackPanel { Margin = new Thickness(6, 0, 2, 0) };
        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var winLabel = b.Window == "5h" ? "5 órás" : "Heti";
        var leftTxt = new TextBlock
        {
            Text = $"{winLabel} · {FormatCountdownShort(b)}",
            FontSize = 10,
            Foreground = (Brush)Resources["FgMutedBrush"],
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetColumn(leftTxt, 0);
        top.Children.Add(leftTxt);

        var pctTxt = new TextBlock
        {
            Text = $"{b.RemainingPercent}%",
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = GetQuotaBrush(b.RemainingPercent),
            Margin = new Thickness(4, 0, 0, 0)
        };
        Grid.SetColumn(pctTxt, 1);
        top.Children.Add(pctTxt);

        panel.Children.Add(top);
        panel.Children.Add(BuildProgressBar(b.RemainingFraction, 5, new Thickness(0, 2, 0, 0)));
        return panel;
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
        if (!string.IsNullOrWhiteSpace(_state.Usage.ErrorMessage))
        {
            var errCard = CreateCard(new Thickness(10, 8, 10, 8));
            errCard.BorderBrush = (Brush)Resources["WarnBrush"];
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "⚠ CLI figyelmeztetés",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["WarnBrush"]
            });
            sp.Children.Add(new TextBlock
            {
                Text = _state.Usage.ErrorMessage,
                FontSize = 11,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0)
            });
            errCard.Child = sp;
            MainContentPanel.Children.Add(errCard);
        }

        var groups = GetVisibleQuotaGroups();
        foreach (var group in groups)
        {
            var card = CreateCard();
            var sp = new StackPanel();

            sp.Children.Add(new TextBlock
            {
                Text = group.Name,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            });

            if (!string.IsNullOrWhiteSpace(group.Description) && !_settings.CompactMode)
            {
                var modelLine = group.Description.Replace("Models within this group:", "Modellek:").Trim();
                sp.Children.Add(new TextBlock
                {
                    Text = modelLine,
                    FontSize = 10.5,
                    Foreground = (Brush)Resources["FgMutedBrush"],
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 6)
                });
            }

            foreach (var b in group.Buckets.OrderBy(x => x.Window == "5h" ? 0 : 1))
            {
                var row = new Grid { Margin = new Thickness(0, 5, 0, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var title = b.Window == "5h" ? "5 órás keret" : "Heti keret";
                var resetInfo = b.HasActiveReset
                    ? $"Reset: {b.ResetTimeUtc!.Value.ToLocalTime():MM.dd. HH:mm} ({FormatCountdownShort(b)})"
                    : "Teljes (nincs aktív időablak)";

                var left = new StackPanel();
                left.Children.Add(new TextBlock
                {
                    Text = title,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Medium,
                    Foreground = (Brush)Resources["FgPrimaryBrush"]
                });
                left.Children.Add(new TextBlock
                {
                    Text = resetInfo,
                    FontSize = 10,
                    Foreground = (Brush)Resources["FgMutedBrush"]
                });
                Grid.SetColumn(left, 0);
                row.Children.Add(left);

                var pct = new TextBlock
                {
                    Text = $"{b.RemainingPercent}%",
                    FontSize = 16,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = GetQuotaBrush(b.RemainingPercent),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(pct, 1);
                row.Children.Add(pct);

                sp.Children.Add(row);
                sp.Children.Add(BuildProgressBar(b.RemainingFraction, 7, new Thickness(0, 3, 0, 4)));
            }

            card.Child = sp;
            MainContentPanel.Children.Add(card);
        }

        if (_settings.ShowAiCredits)
        {
            var credCard = CreateCard();
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel();
            left.Children.Add(new TextBlock
            {
                Text = "Google One AI Kreditek",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            });
            var credVal = _state.Usage.RemainingCredits.HasValue
                ? $"Maradék: {_state.Usage.RemainingCredits.Value:0.##} kredit (túllépéshez)"
                : "Nincs lekérdezve (személyes fiók)";
            left.Children.Add(new TextBlock
            {
                Text = credVal,
                FontSize = 10.5,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(left, 0);
            grid.Children.Add(left);

            var btn = new Button
            {
                Content = "Kezelés ↗",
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

        // Quick conservation tip card
        if (!_settings.CompactMode)
        {
            var tipCard = CreateCard(new Thickness(10, 8, 10, 8));
            tipCard.Child = new TextBlock
            {
                Text = "💡 Kvótakímélő tipp: Használd az Orchestrator módot — a Neon/Carbon High csak tervez és ellenőriz, a kódolást a gyors Helium intézi.",
                FontSize = 11,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                TextWrapping = TextWrapping.Wrap
            };
            MainContentPanel.Children.Add(tipCard);
        }
    }

    private void RenderModelsTab()
    {
        var query = ModelSearchBox.Text?.Trim() ?? "";
        var list = _state.Catalog.AsEnumerable();

        if (_settings.HideUnavailableModels)
            list = list.Where(m => m.IsUnlockedOnAccount);

        if (!string.IsNullOrWhiteSpace(query))
        {
            list = list.Where(m =>
                m.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                m.SummaryHu.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                m.WhenToUseHu.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                m.Provider.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        var items = list.ToList();
        if (items.Count == 0)
        {
            var empty = CreateCard();
            empty.Child = new TextBlock
            {
                Text = "Nincs találat a szűrőkre. Kapcsold ki a „Csak elérhető modellek” opciót a beállításokban (⚙).",
                FontSize = 11.5,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                TextWrapping = TextWrapping.Wrap
            };
            MainContentPanel.Children.Add(empty);
            return;
        }

        foreach (var m in items)
        {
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
                Margin = new Thickness(0, 0, 6, 0),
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
            {
                titleRow.Children.Add(BuildTagBadge("ÚJ", "AccentSoftBrush", "AccentBrush"));
            }
            Grid.SetColumn(titleRow, 0);
            top.Children.Add(titleRow);

            var badgeTxt = !string.IsNullOrWhiteSpace(m.SpeedLabel) ? m.SpeedLabel : m.Provider;
            var speedBadge = BuildTagBadge(badgeTxt, "SubtleTrackBrush", "FgSecondaryBrush");
            Grid.SetColumn(speedBadge, 1);
            top.Children.Add(speedBadge);

            sp.Children.Add(top);

            // Role + Context + Availability meta
            var metaParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(m.RoleLabel)) metaParts.Add(m.RoleLabel);
            if (!string.IsNullOrWhiteSpace(m.ContextWindow)) metaParts.Add(m.ContextWindow);
            if (!string.IsNullOrWhiteSpace(m.PlanAvailability)) metaParts.Add(m.PlanAvailability);

            if (metaParts.Count > 0)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = string.Join("  ·  ", metaParts),
                    FontSize = 10,
                    Foreground = (Brush)Resources["FgMutedBrush"],
                    Margin = new Thickness(0, 2, 0, 4),
                    TextWrapping = TextWrapping.Wrap
                });
            }

            // Summary + When to use
            sp.Children.Add(new TextBlock
            {
                Text = m.WhenToUseHu,
                FontSize = 11,
                Foreground = (Brush)Resources["FgSecondaryBrush"],
                TextWrapping = TextWrapping.Wrap
            });

            if (!string.IsNullOrWhiteSpace(m.RecommendedEffortHu) && !_settings.CompactMode)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = "Effort: " + m.RecommendedEffortHu,
                    FontSize = 10.5,
                    Foreground = (Brush)Resources["FgPrimaryBrush"],
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }

            if (_settings.ShowTokenPricesOnModelCards && m.InputPricePer1M.HasValue && m.OutputPricePer1M.HasValue)
            {
                var priceStrip = new Border
                {
                    Margin = new Thickness(0, 5, 0, 0),
                    Padding = new Thickness(7, 4, 7, 4),
                    CornerRadius = new CornerRadius(5),
                    Background = (Brush)Resources["InputBgBrush"],
                    BorderBrush = (Brush)Resources["DividerBrush"],
                    BorderThickness = new Thickness(1)
                };
                var pg = new Grid();
                pg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                pg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var cacheTxt = m.CacheReadPricePer1M.HasValue
                    ? $" · Cache {FormatUsd(m.CacheReadPricePer1M.Value)}"
                    : "";
                pg.Children.Add(new TextBlock
                {
                    Text = $"In {FormatUsd(m.InputPricePer1M.Value)} · Out {FormatUsd(m.OutputPricePer1M.Value)}{cacheTxt} / 1M",
                    FontSize = 9.5,
                    Foreground = (Brush)Resources["FgSecondaryBrush"],
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                if (m.RelativeQuotaMultiplier.HasValue)
                {
                    var multBadge = BuildBurnBadge(m.RelativeQuotaMultiplier.Value);
                    Grid.SetColumn(multBadge, 1);
                    pg.Children.Add(multBadge);
                }

                priceStrip.Child = pg;
                sp.Children.Add(priceStrip);
            }

            // Effort chips + action buttons
            var bottom = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var chips = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            foreach (var eff in m.AvailableEfforts.Take(5))
            {
                chips.Children.Add(BuildTagBadge(eff, "SubtleTrackBrush", "FgSecondaryBrush", marginLeft: 0, marginRight: 4));
            }
            Grid.SetColumn(chips, 0);
            bottom.Children.Add(chips);

            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            if (!string.IsNullOrWhiteSpace(m.CliSampleId) && m.IsUnlockedOnAccount)
            {
                var copyBtn = new Button
                {
                    Content = "CLI",
                    ToolTip = $"Másolás: agy --model {m.CliSampleId}",
                    Style = (Style)Resources["PillActionBtnStyle"],
                    Margin = new Thickness(0, 0, 4, 0)
                };
                var cmd = $"agy --model {m.CliSampleId}";
                copyBtn.Click += (_, _) => CopyToClipboard(cmd, $"Másolva: {cmd}");
                actions.Children.Add(copyBtn);
            }

            var docsBtn = new Button
            {
                Content = "↗",
                ToolTip = "Hivatalos leírás megnyitása",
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
        var intro = new TextBlock
        {
            Text = "Gyors döntési útmutató: melyik feladatot milyen modellel és Thinking Efforttal indítsd el?",
            FontSize = 11,
            Foreground = (Brush)Resources["FgSecondaryBrush"],
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 0, 2, 8)
        };
        MainContentPanel.Children.Add(intro);

        foreach (var item in DocsSyncService.BuildEffortGuide())
        {
            var card = CreateCard();
            var sp = new StackPanel();

            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            top.Children.Add(new TextBlock
            {
                Text = item.TaskTitleHu,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            });

            var tierColorKey = item.QuotaTier switch
            {
                "low" => "SuccessBrush",
                "med" => "AccentBrush",
                "high" => "WarnBrush",
                _ => "DangerBrush"
            };
            var badge = BuildTagBadge(item.EffortLevel, "SubtleTrackBrush", tierColorKey);
            Grid.SetColumn(badge, 1);
            top.Children.Add(badge);
            sp.Children.Add(top);

            sp.Children.Add(new TextBlock
            {
                Text = item.ExamplesHu,
                FontSize = 10.5,
                Foreground = (Brush)Resources["FgMutedBrush"],
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 5)
            });

            var recRow = new Grid();
            recRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            recRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var recSp = new StackPanel();
            recSp.Children.Add(new TextBlock
            {
                Text = $"Ajánlott: {item.RecommendedModel}",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"]
            });
            recSp.Children.Add(new TextBlock
            {
                Text = item.QuotaImpactHu,
                FontSize = 10,
                Foreground = (Brush)Resources[tierColorKey]
            });
            recRow.Children.Add(recSp);

            var copyBtn = new Button
            {
                Content = "CLI másolás",
                Style = (Style)Resources["PillActionBtnStyle"],
                VerticalAlignment = VerticalAlignment.Center
            };
            var cmd = item.CliCommand;
            copyBtn.Click += (_, _) => CopyToClipboard(cmd, $"Másolva: {cmd}");
            Grid.SetColumn(copyBtn, 1);
            recRow.Children.Add(copyBtn);
            sp.Children.Add(recRow);

            if (!_settings.CompactMode)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = item.TipHu,
                    FontSize = 10.5,
                    Foreground = (Brush)Resources["FgSecondaryBrush"],
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }

            card.Child = sp;
            MainContentPanel.Children.Add(card);
        }
    }

    private void RenderPricingTab()
    {
        // Compact 2-pill sub-switcher: Modell árak (1M) | Előfizetések
        var subBar = new Border
        {
            Padding = new Thickness(3),
            Margin = new Thickness(0, 0, 0, 8),
            CornerRadius = new CornerRadius(7),
            Background = (Brush)Resources["CardBgBrush"],
            BorderBrush = (Brush)Resources["CardBorderBrush"],
            BorderThickness = new Thickness(1)
        };
        var subGrid = new UniformGrid { Columns = 2 };
        subGrid.Children.Add(BuildSubTabButton("Modell árak (1M)", "Models"));
        subGrid.Children.Add(BuildSubTabButton("Előfizetések", "Plans"));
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
        // Sort bar
        var sortRow = new Grid { Margin = new Thickness(2, 0, 2, 7) };
        sortRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sortRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var srcLabel = _state.PricingFetchedAtUtc.HasValue
            ? $"Élő API árak ({_state.PricingFetchedAtUtc.Value.ToLocalTime():HH:mm})"
            : "Referencia API árak";
        sortRow.Children.Add(new TextBlock
        {
            Text = srcLabel,
            FontSize = 10.5,
            Foreground = (Brush)Resources["FgMutedBrush"],
            VerticalAlignment = VerticalAlignment.Center
        });

        var sortBtns = new StackPanel { Orientation = Orientation.Horizontal };
        sortBtns.Children.Add(BuildSortPill("Blended", "Blended"));
        sortBtns.Children.Add(BuildSortPill("Out", "Output"));
        sortBtns.Children.Add(BuildSortPill("In", "Input"));
        Grid.SetColumn(sortBtns, 1);
        sortRow.Children.Add(sortBtns);
        MainContentPanel.Children.Add(sortRow);

        var items = _state.Catalog
            .Where(m => m.InputPricePer1M.HasValue && m.OutputPricePer1M.HasValue && m.BlendedPricePer1M.HasValue)
            .Where(m => !_settings.HideUnavailableModels || m.IsUnlockedOnAccount)
            .ToList();

        Func<ModelCatalogItem, double> metricSelector = _settings.PricingSortBy switch
        {
            "Output" => m => m.OutputPricePer1M!.Value,
            "Input" => m => m.InputPricePer1M!.Value,
            _ => m => m.BlendedPricePer1M!.Value
        };
        string metricUnit = _settings.PricingSortBy switch
        {
            "Output" => "Out",
            "Input" => "In",
            _ => "3:1"
        };

        items = [.. items.OrderBy(metricSelector).ThenBy(m => m.Name)];
        double maxMetric = items.Count > 0 ? items.Max(metricSelector) : 1.0;
        if (maxMetric <= 0) maxMetric = 1.0;

        foreach (var m in items)
        {
            double val = metricSelector(m);
            double ratio = Math.Clamp(val / maxMetric, 0.04, 1.0);

            var card = CreateCard(new Thickness(10, 7, 10, 7));
            var sp = new StackPanel();

            // Row 1: Dot + Model name + Multiplier badge + headline price
            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            nameRow.Children.Add(new Ellipse
            {
                Width = 6.5, Height = 6.5,
                Fill = m.IsUnlockedOnAccount ? (Brush)Resources["SuccessBrush"] : (Brush)Resources["FgMutedBrush"],
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            nameRow.Children.Add(new TextBlock
            {
                Text = m.Name.Replace(" (thinking)", "", StringComparison.OrdinalIgnoreCase),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"],
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            if (m.RelativeQuotaMultiplier.HasValue)
                nameRow.Children.Add(BuildBurnBadge(m.RelativeQuotaMultiplier.Value, marginLeft: 5));
            top.Children.Add(nameRow);

            var priceTxt = new TextBlock
            {
                Text = $"{FormatUsd(val)} / 1M ({metricUnit})",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Resources["FgPrimaryBrush"],
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(priceTxt, 1);
            top.Children.Add(priceTxt);
            sp.Children.Add(top);

            // Row 2: Horizontal benchmark cost bar
            sp.Children.Add(BuildCostBar(ratio, m.RelativeQuotaMultiplier ?? 1.0, 5, new Thickness(0, 4, 0, 5)));

            // Row 3: 3-column crisp breakdown
            var breakdown = new UniformGrid { Columns = 3 };
            breakdown.Children.Add(BuildMiniMetric("Input", FormatUsd(m.InputPricePer1M!.Value)));
            breakdown.Children.Add(BuildMiniMetric("Out + Think", FormatUsd(m.OutputPricePer1M!.Value)));
            breakdown.Children.Add(BuildMiniMetric("Cache", m.CacheReadPricePer1M.HasValue ? FormatUsd(m.CacheReadPricePer1M.Value) : "–"));
            sp.Children.Add(breakdown);

            // Row 4: Throughput + Typical task cost estimate
            if (!_settings.CompactMode && (!string.IsNullOrWhiteSpace(m.ThroughputLabel) || !string.IsNullOrWhiteSpace(m.TypicalTaskEstimateHu)))
            {
                var footParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(m.ThroughputLabel)) footParts.Add("⚡ " + m.ThroughputLabel);
                if (!string.IsNullOrWhiteSpace(m.TypicalTaskEstimateHu)) footParts.Add(m.TypicalTaskEstimateHu);
                sp.Children.Add(new TextBlock
                {
                    Text = string.Join("  ·  ", footParts),
                    FontSize = 9.5,
                    Foreground = (Brush)Resources["FgMutedBrush"],
                    Margin = new Thickness(0, 4, 0, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
            }

            card.Child = sp;
            MainContentPanel.Children.Add(card);
        }

        // Thinking Effort -> Token & Cost impact card
        var thinkCard = CreateCard(new Thickness(10, 8, 10, 8));
        var tsp = new StackPanel();
        tsp.Children.Add(new TextBlock
        {
            Text = "🧠 Thinking Effort → token és költség hatás",
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)Resources["FgPrimaryBrush"],
            Margin = new Thickness(0, 0, 0, 3)
        });
        tsp.Children.Add(new TextBlock
        {
            Text = "A gondolkodási tokenek az Output áron (5× drágább!) fogynak a kvótából:\n" +
                   "• Low: ~0.5–1× thinking token (legolcsóbb)\n" +
                   "• Medium: ~1.5–2× (kiegyensúlyozott napi alap)\n" +
                   "• High: ~3–4× (tervezéshez / debug)\n" +
                   "• XHigh: ~5–7× (extrém fogyasztás)",
            FontSize = 10,
            Foreground = (Brush)Resources["FgSecondaryBrush"],
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 14.5
        });
        thinkCard.Child = tsp;
        MainContentPanel.Children.Add(thinkCard);

        // Quick external benchmark links
        var btnRow = new UniformGrid { Columns = 2, Margin = new Thickness(0, 2, 0, 4) };
        var aaBtn = new Button
        {
            Content = "Artificial Analysis ↗",
            Style = (Style)Resources["PillActionBtnStyle"],
            Padding = new Thickness(8, 5, 8, 5),
            Margin = new Thickness(0, 0, 4, 0)
        };
        aaBtn.Click += (_, _) => OpenUrl("https://artificialanalysis.ai/models");
        btnRow.Children.Add(aaBtn);

        var apiBtn = new Button
        {
            Content = "Gemini API árak ↗",
            Style = (Style)Resources["PillActionBtnStyle"],
            Padding = new Thickness(8, 5, 8, 5),
            Margin = new Thickness(4, 0, 0, 0)
        };
        apiBtn.Click += (_, _) => OpenUrl("https://antigravity.google/docs/gemini-api");
        btnRow.Children.Add(apiBtn);
        MainContentPanel.Children.Add(btnRow);

        MainContentPanel.Children.Add(new TextBlock
        {
            Text = "Forrás: OpenRouter API élő listaárai. Az Antigravity előfizetésben a közös kvóta arányosan fogy (a 3×–5× drágább modell gyorsabban meríti).",
            FontSize = 9.5,
            Foreground = (Brush)Resources["FgMutedBrush"],
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 2, 2, 6)
        });
    }

    private Button BuildSortPill(string label, string sortKey)
    {
        bool active = string.Equals(_settings.PricingSortBy, sortKey, StringComparison.OrdinalIgnoreCase);
        var btn = new Button
        {
            Content = label,
            Padding = new Thickness(6, 2, 6, 2),
            Margin = new Thickness(3, 0, 0, 0),
            FontSize = 9.5,
            FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
            Cursor = Cursors.Hand,
            BorderThickness = new Thickness(1),
            Background = active ? (Brush)Resources["AccentSoftBrush"] : Brushes.Transparent,
            BorderBrush = active ? (Brush)Resources["BannerBorderBrush"] : (Brush)Resources["CardBorderBrush"],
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

    private StackPanel BuildMiniMetric(string label, string value)
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 9.5,
            Foreground = (Brush)Resources["FgMutedBrush"]
        });
        sp.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)Resources["FgPrimaryBrush"]
        });
        return sp;
    }

    private Border BuildBurnBadge(double multiplier, double marginLeft = 6)
    {
        string fgKey = multiplier <= 1.15 ? "SuccessBrush"
            : multiplier <= 2.1 ? "WarnBrush"
            : "DangerBrush";
        return BuildTagBadge(
            string.Format(CultureInfo.InvariantCulture, "{0:0.0}×", multiplier),
            "SubtleTrackBrush",
            fgKey,
            marginLeft: marginLeft);
    }

    private FrameworkElement BuildCostBar(double normalizedRatio, double multiplier, double height, Thickness margin)
    {
        double clamped = Math.Clamp(normalizedRatio, 0.04, 1.0);
        string colorKey = multiplier <= 1.15 ? "SuccessBrush"
            : multiplier <= 1.5 ? "AccentBrush"
            : multiplier <= 2.1 ? "WarnBrush"
            : "DangerBrush";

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

    private static string FormatUsd(double pricePer1M)
    {
        if (pricePer1M < 0.1)
            return string.Format(CultureInfo.InvariantCulture, "${0:0.000}", pricePer1M);
        return string.Format(CultureInfo.InvariantCulture, "${0:0.00}", pricePer1M);
    }

    private void RenderPricingPlansSubTab()
    {
        var infoTxt = new TextBlock
        {
            Text = "Személyes Google fiók csomagok (tájékoztató USD árak, friss részletek a hivatalos oldalon):",
            FontSize = 11,
            Foreground = (Brush)Resources["FgSecondaryBrush"],
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 0, 2, 8)
        };
        MainContentPanel.Children.Add(infoTxt);

        foreach (var p in _state.Plans)
        {
            var card = CreateCard();
            if (p.IsHighlighted)
            {
                card.BorderBrush = (Brush)Resources["BannerBorderBrush"];
                card.Background = (Brush)Resources["BannerBgBrush"];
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
                nameStack.Children.Add(BuildTagBadge("Legnépszerűbb", "AccentSoftBrush", "AccentBrush"));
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

            foreach (var h in p.HighlightsHu)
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

        var btnRow = new UniformGrid { Columns = 2, Margin = new Thickness(0, 2, 0, 6) };
        var plansBtn = new Button
        {
            Content = "Hivatalos csomagok ↗",
            Style = (Style)Resources["PillActionBtnStyle"],
            Padding = new Thickness(8, 6, 8, 6),
            Margin = new Thickness(0, 0, 4, 0)
        };
        plansBtn.Click += (_, _) => OpenUrl("https://one.google.com/about/google-ai-plans/");
        btnRow.Children.Add(plansBtn);

        var creditsBtn = new Button
        {
            Content = "AI Kreditek ↗",
            Style = (Style)Resources["PillActionBtnStyle"],
            Padding = new Thickness(8, 6, 8, 6),
            Margin = new Thickness(4, 0, 0, 0)
        };
        creditsBtn.Click += (_, _) => OpenUrl("https://one.google.com/ai/credits");
        btnRow.Children.Add(creditsBtn);

        MainContentPanel.Children.Add(btnRow);
    }

    private void RenderFooter()
    {
        var cliVer = string.IsNullOrWhiteSpace(_state.Usage.InstalledCliVersion)
            ? "–"
            : $"v{_state.Usage.InstalledCliVersion}";
        CliVersionText.Text = $"CLI: {cliVer}";

        if (_settings.ShowRamInFooter)
        {
            try
            {
                using var proc = Process.GetCurrentProcess();
                double mb = proc.WorkingSet64 / (1024.0 * 1024.0);
                RamText.Text = $"RAM: {mb:0.0} MB";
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
        Margin = new Thickness(0, 0, 0, _settings.CompactMode ? 6 : 8),
        Padding = padding ?? new Thickness(11, _settings.CompactMode ? 7 : 9, 11, _settings.CompactMode ? 7 : 9),
        CornerRadius = new CornerRadius(9),
        Background = (Brush)Resources["CardBgBrush"],
        BorderBrush = (Brush)Resources["CardBorderBrush"],
        BorderThickness = new Thickness(1)
    };

    private Border BuildTagBadge(string text, string bgKey, string fgKey, double marginLeft = 6, double marginRight = 0) => new()
    {
        Background = (Brush)Resources[bgKey],
        CornerRadius = new CornerRadius(4),
        Padding = new Thickness(5, 1.5, 5, 1.5),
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

    private FrameworkElement BuildProgressBar(double fraction, double height, Thickness margin)
    {
        double clamped = Math.Clamp(fraction, 0.0, 1.0);
        int pct = (int)Math.Round(clamped * 100.0);

        var track = new Grid { Height = height, Margin = margin };
        track.Children.Add(new Border
        {
            Background = (Brush)Resources["SubtleTrackBrush"],
            CornerRadius = new CornerRadius(height / 2.0)
        });

        var fillGrid = new Grid();
        fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(clamped, 0.015), GridUnitType.Star) });
        fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1.0 - clamped, 0.0001), GridUnitType.Star) });

        var fill = new Border
        {
            Background = GetQuotaBrush(pct),
            CornerRadius = new CornerRadius(height / 2.0)
        };
        Grid.SetColumn(fill, 0);
        fillGrid.Children.Add(fill);
        track.Children.Add(fillGrid);
        return track;
    }

    private List<QuotaGroup> GetVisibleQuotaGroups()
    {
        var result = new List<QuotaGroup>();
        foreach (var g in _state.Usage.Groups)
        {
            bool isGemini = g.Name.Contains("Gemini", StringComparison.OrdinalIgnoreCase);
            bool is3p = g.Name.Contains("Claude", StringComparison.OrdinalIgnoreCase) ||
                        g.Name.Contains("GPT", StringComparison.OrdinalIgnoreCase) ||
                        !isGemini;

            if (isGemini && _settings.ShowGeminiQuotas) result.Add(g);
            else if (is3p && _settings.ShowThirdPartyQuotas) result.Add(g);
        }
        return result;
    }

    private int? GetLowestVisiblePercent()
    {
        int? lowest = null;
        foreach (var g in GetVisibleQuotaGroups())
        {
            foreach (var b in g.Buckets)
            {
                if (!lowest.HasValue || b.RemainingPercent < lowest.Value)
                    lowest = b.RemainingPercent;
            }
        }
        return lowest;
    }

    private Brush GetQuotaBrush(int? percent)
    {
        if (!percent.HasValue) return (Brush)Resources["AccentBrush"];
        if (percent.Value >= 50) return (Brush)Resources["SuccessBrush"];
        if (percent.Value >= 20) return (Brush)Resources["WarnBrush"];
        return (Brush)Resources["DangerBrush"];
    }

    private static string FormatCountdownShort(QuotaBucket b)
    {
        if (!b.HasActiveReset) return "teljes";
        var rem = b.ResetTimeUtc!.Value - DateTimeOffset.UtcNow;
        if (rem.TotalSeconds <= 0) return "hamarosan";
        if (rem.TotalDays >= 1) return $"{(int)rem.TotalDays}n {rem.Hours}ó";
        if (rem.TotalHours >= 1) return $"{(int)rem.TotalHours}ó {rem.Minutes}p";
        return $"{Math.Max(1, (int)rem.TotalMinutes)}p";
    }

    private static bool IsNewerVersion(string latest, string current)
    {
        if (Version.TryParse(latest.TrimStart('v'), out var lv) &&
            Version.TryParse(current.TrimStart('v'), out var cv))
        {
            return lv > cv;
        }
        return false;
    }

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
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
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
            if (_isSettingsOpen)
            {
                ToggleSettingsView(false);
            }
            else
            {
                HideFlyout();
            }
            e.Handled = true;
        }
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e) => RefreshRequested?.Invoke();

    private void PinBtn_Click(object sender, RoutedEventArgs e)
    {
        _isPinned = !_isPinned;
        PinBtn.Content = _isPinned ? "\uE840" : "\uE718";
        PinBtn.Foreground = _isPinned ? (Brush)Resources["AccentBrush"] : (Brush)Resources["FgSecondaryBrush"];
        PinBtn.ToolTip = _isPinned ? "Kitűzés feloldása" : "Ablak kitűzése";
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

        _storage.SaveSettings(_settings);
        ApplyCompactSizing();
        RenderAll();
        SettingsChanged?.Invoke();
    }

    private void SettingsCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressControlEvents) return;

        if (CmbTheme.SelectedItem is ComboBoxItem tItem && tItem.Tag is string tTag)
            _settings.ThemePreference = tTag;
        if (CmbRefresh.SelectedItem is ComboBoxItem rItem && int.TryParse(rItem.Tag?.ToString(), out int mins))
            _settings.RefreshIntervalMinutes = mins;

        _storage.SaveSettings(_settings);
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
            ShowToast("Nem sikerült módosítani az automatikus indítást");
            SyncStartupCheckbox();
            return;
        }
        ShowToast(want ? "Bekapcsolva: indítás a Windows-zal" : "Kikapcsolva: indítás a Windows-zal");
        StartupToggled?.Invoke();
    }

    private void ReleaseBanner_Click(object sender, MouseButtonEventArgs e)
    {
        var url = string.IsNullOrWhiteSpace(_state.Releases.LatestModelUrl)
            ? "https://antigravity.google/docs/changelog"
            : _state.Releases.LatestModelUrl;
        OpenUrl(url);
    }

    private void DocsLink_Click(object sender, MouseButtonEventArgs e) =>
        OpenUrl("https://antigravity.google/docs/models");
}
