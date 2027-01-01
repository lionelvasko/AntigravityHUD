using System.IO;
using AntigravityHUD.Desktop.Pages;
using AntigravityHUD.Desktop.Services;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Native;
using AntigravityHUD.Shared.Services;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;
using WinRT.Interop;

namespace AntigravityHUD.Desktop;

public sealed partial class MainWindow : Window
{
    private readonly DesktopAppState _appState;
    private readonly DispatcherTimer _toastTimer;
    private readonly DispatcherTimer _refreshTimer;
    private readonly CancellationTokenSource _activateCts = new();
    private EventWaitHandle? _activateEvent;
    private string _currentTag = "Overview";

    public MainWindow()
    {
        InitializeComponent();

        _appState = new DesktopAppState();

        // Real Windows 11 Mica Alt backdrop (with Base & Acrylic fallbacks)
        TryApplyBackdrop();

        // Custom title bar + rounded Win11 corners
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        ConfigureWindowGeometry();

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.0) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            ToastBorder.Visibility = Visibility.Collapsed;
        };

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _refreshTimer.Tick += OnMinuteTick;

        _appState.StateUpdated += OnStateUpdated;
        _appState.ThemeChanged += ApplyThemePreference;
        _appState.ToastRequested += ShowToast;
        _appState.NavigateRequested += NavigateToTag;

        _appState.StartWatcher(action => DispatcherQueue.TryEnqueue(() => action()));
        StartActivateListener();

        ApplyThemePreference();
        UpdateTitleChrome();

        // Initial page selection
        NavView.SelectedItem = NavView.MenuItems[0];
        NavigateToTag("Overview");

        _refreshTimer.Start();
        Closed += MainWindow_Closed;

        // Trigger async live refresh & optional update check on open
        _ = _appState.RefreshAsync(forceDocs: false);
        if (_appState.Settings.AutoCheckUpdatesOnStartup)
        {
            _ = CheckUpdatesOnStartupAsync();
        }
    }

    private async Task CheckUpdatesOnStartupAsync()
    {
        bool found = await _appState.CheckForUpdatesAsync(manual: false);
        if (found && _appState.Settings.AutoInstallUpdates)
        {
            await _appState.DownloadAndApplyUpdateAsync(() => DispatcherQueue.TryEnqueue(Close));
        }
    }

    private void TryApplyBackdrop()
    {
        try
        {
            SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
            return;
        }
        catch { }

        try
        {
            SystemBackdrop = new MicaBackdrop { Kind = MicaKind.Base };
            return;
        }
        catch { }

        try
        {
            SystemBackdrop = new DesktopAcrylicBackdrop();
        }
        catch { }
    }

    private void ConfigureWindowGeometry()
    {
        var hwnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);

        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
        if (File.Exists(iconPath))
        {
            appWindow.SetIcon(iconPath);
        }

        int width = 1180;
        int height = 760;
        appWindow.Resize(new SizeInt32(width, height));

        // Center on current display work area
        var displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
        if (displayArea is not null)
        {
            var wa = displayArea.WorkArea;
            int x = wa.X + (wa.Width - width) / 2;
            int y = wa.Y + (wa.Height - height) / 2;
            appWindow.Move(new PointInt32(x, y));
        }

        // Apply DWM rounded corners & dark/light frame matching Win11
        int cornerPref = Win32Native.DWMWCP_ROUND;
        Win32Native.DwmSetWindowAttribute(hwnd, Win32Native.DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));
    }

    private void ApplyThemePreference()
    {
        var pref = _appState.Settings.ThemePreference;
        RootGrid.RequestedTheme = pref switch
        {
            "Dark" => ElementTheme.Dark,
            "Light" => ElementTheme.Light,
            _ => ElementTheme.Default
        };

        bool isDark = pref switch
        {
            "Dark" => true,
            "Light" => false,
            _ => Win32Native.IsAppsDarkTheme()
        };

        var hwnd = WindowNative.GetWindowHandle(this);
        int darkFlag = isDark ? 1 : 0;
        Win32Native.DwmSetWindowAttribute(hwnd, Win32Native.DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkFlag, sizeof(int));

        ThemeIcon.Glyph = isDark ? "\uE706" : "\uE708"; // Sun when dark, Moon when light

        DispatcherQueue.TryEnqueue(() =>
        {
            UpdateTitleChrome();
            RefreshCurrentPage();
        });
    }

    private void StartActivateListener()
    {
        try
        {
            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, HudStateCoordinator.DesktopActivateEventName);
            Task.Run(() =>
            {
                var handles = new[] { _activateEvent, _activateCts.Token.WaitHandle };
                while (!_activateCts.Token.IsCancellationRequested)
                {
                    int idx = WaitHandle.WaitAny(handles);
                    if (idx == 0)
                    {
                        DispatcherQueue.TryEnqueue(() =>
                        {
                            var hwnd = WindowNative.GetWindowHandle(this);
                            Win32Native.SetForegroundWindow(hwnd);
                            Activate();
                        });
                    }
                    else break;
                }
            }, _activateCts.Token);
        }
        catch { }
    }

    private int _minutesElapsed;
    private void OnMinuteTick(object? sender, object e)
    {
        _minutesElapsed++;
        UpdateTitleChrome();
        RefreshCurrentPage();

        int interval = _appState.Settings.RefreshIntervalMinutes;
        if (interval > 0 && _minutesElapsed >= interval)
        {
            _minutesElapsed = 0;
            _ = _appState.RefreshAsync(forceDocs: false);
        }
    }

    private void OnStateUpdated()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            UpdateTitleChrome();
            RefreshCurrentPage();
        });
    }

    private void UpdateTitleChrome()
    {
        var l = _appState.Lang;
        bool refreshing = _appState.IsRefreshing;
        RefreshRing.IsActive = refreshing;
        RefreshRing.Visibility = refreshing ? Visibility.Visible : Visibility.Collapsed;
        RefreshIcon.Visibility = refreshing ? Visibility.Collapsed : Visibility.Visible;
        RefreshBtn.IsEnabled = !refreshing;
        RefreshBtnText.Text = LocalizationService.T(l, "btn.refresh");
        ToolTipService.SetToolTip(RefreshBtn, LocalizationService.T(l, "tooltip.refresh_live"));
        ToolTipService.SetToolTip(ThemeToggleBtn, LocalizationService.T(l, "tooltip.theme_toggle"));

        NavOverview.Content = LocalizationService.T(l, "tab.overview");
        NavQuotas.Content = LocalizationService.T(l, "tab.quotas");
        NavModels.Content = LocalizationService.T(l, "tab.models");
        NavEffort.Content = LocalizationService.T(l, "tab.effort");
        NavPricing.Content = LocalizationService.T(l, "tab.pricing");
        if (NavView.SettingsItem is NavigationViewItem settingsItem)
            settingsItem.Content = LocalizationService.T(l, "settings.title");

        var ver = _appState.Cache.Usage.InstalledCliVersion;
        TitleCliBadge.Text = string.IsNullOrWhiteSpace(ver) ? "CLI –" : $"CLI v{ver}";

        var tier = HudFormatters.GetQuotaTier(HudFormatters.GetLowestVisiblePercent(_appState.Cache, _appState.Settings));
        var brushKey = tier switch
        {
            QuotaTier.Healthy => "HudSuccessBrush",
            QuotaTier.Warning => "HudWarnBrush",
            QuotaTier.Critical => "HudDangerBrush",
            _ => "HudAccentBrush"
        };
        TitleStatusDot.Fill = ThemeBrushHelper.Resolve(RootGrid, brushKey, Color.FromArgb(255, 96, 165, 250));

        if (_appState.AvailableUpdate is not null)
        {
            UpdateInfoBar.Title = LocalizationService.Tf(l, "update.available_title", _appState.AvailableUpdate.LatestVersion);
            UpdateInfoBar.Message = _appState.IsDownloadingUpdate
                ? LocalizationService.T(l, "update.downloading")
                : LocalizationService.Tf(l, "update.available_msg", _appState.AvailableUpdate.CurrentVersion);
            ApplyUpdateBtn.Content = LocalizationService.T(l, "update.btn_now");
            ApplyUpdateBtn.IsEnabled = !_appState.IsDownloadingUpdate;
            UpdateInfoBar.IsOpen = true;
        }
        else
        {
            UpdateInfoBar.IsOpen = false;
        }
    }

    private void ApplyUpdateBtn_Click(object sender, RoutedEventArgs e)
    {
        _ = _appState.DownloadAndApplyUpdateAsync(() => DispatcherQueue.TryEnqueue(Close));
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            NavigateToTag("Settings");
            return;
        }

        if (args.SelectedItemContainer?.Tag is string tag)
        {
            NavigateToTag(tag);
        }
    }

    private void NavigateToTag(string tag)
    {
        _currentTag = tag;
        Type pageType = tag switch
        {
            "Quotas" => typeof(QuotasPage),
            "Models" => typeof(ModelsPage),
            "Effort" => typeof(EffortPage),
            "Pricing" => typeof(PricingPage),
            "Settings" => typeof(SettingsPage),
            _ => typeof(OverviewPage)
        };

        if (ContentFrame.CurrentSourcePageType != pageType)
        {
            ContentFrame.Navigate(pageType);
        }

        // Sync NavigationView selected item if triggered programmatically
        if (tag == "Settings")
        {
            NavView.SelectedItem = NavView.SettingsItem;
        }
        else
        {
            foreach (var item in NavView.MenuItems)
            {
                if (item is NavigationViewItem nvi && string.Equals(nvi.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
                {
                    if (!ReferenceEquals(NavView.SelectedItem, nvi))
                        NavView.SelectedItem = nvi;
                    break;
                }
            }
        }

        BindCurrentPage();
    }

    private void BindCurrentPage()
    {
        switch (ContentFrame.Content)
        {
            case OverviewPage p: p.Bind(_appState); break;
            case QuotasPage p: p.Bind(_appState); break;
            case ModelsPage p: p.Bind(_appState); break;
            case EffortPage p: p.Bind(_appState); break;
            case PricingPage p: p.Bind(_appState); break;
            case SettingsPage p: p.Bind(_appState); break;
        }
    }

    private void RefreshCurrentPage()
    {
        switch (ContentFrame.Content)
        {
            case OverviewPage p: p.RefreshUI(); break;
            case QuotasPage p: p.RefreshUI(); break;
            case ModelsPage p: p.RefreshUI(); break;
            case EffortPage p: p.RefreshUI(); break;
            case PricingPage p: p.RefreshUI(); break;
            case SettingsPage p: p.RefreshUI(); break;
        }
    }

    private void ShowToast(string message)
    {
        ToastText.Text = message;
        ToastBorder.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        _minutesElapsed = 0;
        _ = _appState.RefreshAsync(forceDocs: true);
    }

    private void ThemeToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        bool currentlyDark = _appState.Settings.ThemePreference switch
        {
            "Dark" => true,
            "Light" => false,
            _ => Win32Native.IsAppsDarkTheme()
        };
        _appState.Settings.ThemePreference = currentlyDark ? "Light" : "Dark";
        _appState.SaveSettings();
    }

    private void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        _refreshTimer.Stop();
        _toastTimer.Stop();
        _activateCts.Cancel();
        _activateEvent?.Dispose();
        _activateCts.Dispose();
        _appState.Dispose();
    }
}
