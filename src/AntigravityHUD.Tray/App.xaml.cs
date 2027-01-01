using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Native;
using AntigravityHUD.Shared.Services;
using AntigravityHUD.Tray.Services;
using AntigravityHUD.Tray.UI;

namespace AntigravityHUD.Tray;

public partial class App : Application
{
    private Mutex? _mutex;
    private EventWaitHandle? _activateEvent;
    private CancellationTokenSource? _appCts;
    private IDisposable? _watcher;

    private SettingsAndStartupService _storage = null!;
    private HudStateCoordinator _coordinator = null!;
    private AppUpdateService _updater = null!;
    private AppUpdateInfo? _pendingUpdate;
    private UserSettings _settings = null!;
    private CachedState _state = null!;
    private TrayHostService? _tray;
    private FlyoutWindow? _flyout;
    private DispatcherTimer? _tickTimer;
    private bool _refreshInProgress;
    private bool _isDownloadingUpdate;
    private int _minutesSinceLastCliRefresh;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            try
            {
                var dir = SettingsAndStartupService.ResolveSharedDataDirectory();
                Directory.CreateDirectory(dir);
                var logPath = Path.Combine(dir, "tray-crash.log");
                File.AppendAllText(logPath, $"[{DateTimeOffset.Now:O}] {args.Exception}{Environment.NewLine}{Environment.NewLine}");
            }
            catch { }
        };

        var args = e.Args;
        if (args.Any(a => a.Equals("--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            await RunSelfTestAsync();
            return;
        }

        bool startMinimized = args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

        _mutex = new Mutex(initiallyOwned: true, HudStateCoordinator.TrayMutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            try
            {
                using var evt = EventWaitHandle.OpenExisting(HudStateCoordinator.TrayActivateEventName);
                evt.Set();
            }
            catch { }
            Shutdown(0);
            return;
        }

        _appCts = new CancellationTokenSource();
        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, HudStateCoordinator.TrayActivateEventName);
        StartActivationListener(_appCts.Token);

        _storage = new SettingsAndStartupService();
        _coordinator = new HudStateCoordinator(_storage);
        _updater = new AppUpdateService();
        _settings = _storage.LoadSettings();
        _state = _storage.LoadCache();

        if (_state.Catalog.Count == 0 || _state.Plans.Count == 0)
        {
            var docs = new DocsSyncService();
            docs.RefreshCatalogUnlockFlags(_state);
            _ = docs.SyncLiveDocsAsync(_state, force: false, _appCts.Token);
        }

        _tray = new TrayHostService(() => _storage.IsStartupEnabled(), () => _settings);
        _tray.SetGlobalHotkeyEnabled(_settings.EnableGlobalHotkey);
        _tray.ToggleRequested += () => Dispatcher.Invoke(() => _flyout?.ToggleFlyout());
        _tray.OpenDesktopRequested += () => Dispatcher.Invoke(() =>
        {
            _flyout?.HideFlyout();
            if (!HudStateCoordinator.LaunchOrFocusDesktop())
                _flyout?.ShowToastPublic(LocalizationService.T(_settings.Language, "toast.desktop_missing"));
        });
        _tray.RefreshRequested += () => Dispatcher.Invoke(() => _ = RefreshAllAsync(forceDocs: true));
        _tray.ToggleStartupRequested += () => Dispatcher.Invoke(() =>
        {
            bool next = !_storage.IsStartupEnabled();
            _storage.SetStartupEnabled(next);
            _flyout?.SyncStartupCheckbox();
        });
        _tray.TrayMetricSourceSelected += src => Dispatcher.Invoke(() =>
        {
            _settings.TrayMetricSource = LocalizationService.NormalizeTraySource(src);
            _storage.SaveSettings(_settings);
            _flyout?.ApplyExternalSettings(_settings);
            UpdateTrayFromState();
        });
        _tray.TrayMetricWindowSelected += win => Dispatcher.Invoke(() =>
        {
            _settings.TrayMetricWindow = LocalizationService.NormalizeTrayWindow(win);
            _storage.SaveSettings(_settings);
            _flyout?.ApplyExternalSettings(_settings);
            UpdateTrayFromState();
        });
        _tray.LanguageSelected += lang => Dispatcher.Invoke(() =>
        {
            _settings.Language = LocalizationService.NormalizeLanguage(lang);
            _storage.SaveSettings(_settings);
            _flyout?.ApplyExternalSettings(_settings);
            UpdateTrayFromState();
        });
        _tray.OpenDocsRequested += () =>
        {
            try { Process.Start(new ProcessStartInfo("https://antigravity.google/docs/models") { UseShellExecute = true }); }
            catch { }
        };
        _tray.ExitRequested += () => Dispatcher.Invoke(() => Shutdown(0));
        _tray.ThemeChanged += () => Dispatcher.Invoke(() => _flyout?.RefreshThemeFromSystem());

        _flyout = new FlyoutWindow(_settings, _state, _storage);
        _flyout.RefreshRequested += () => _ = RefreshAllAsync(forceDocs: true);
        _flyout.CheckUpdateRequested += () => _ = CheckForUpdatesAsync(manual: true);
        _flyout.ApplyUpdateRequested += () => _ = ApplyPendingUpdateAsync();
        _flyout.OpenDesktopRequested += () =>
        {
            _flyout?.HideFlyout();
            if (!HudStateCoordinator.LaunchOrFocusDesktop())
            {
                _flyout?.ShowFlyout();
                _flyout?.ShowToastPublic(LocalizationService.T(_settings.Language, "toast.desktop_missing"));
            }
        };
        _flyout.SettingsChanged += () =>
        {
            _tray?.SetGlobalHotkeyEnabled(_settings.EnableGlobalHotkey);
            UpdateTrayFromState();
        };

        _watcher = HudStateCoordinator.StartCrossProcessWatcher(
            _storage.DataDirectory,
            onCacheOrHistoryChanged: () => Dispatcher.Invoke(() =>
            {
                if (_refreshInProgress) return;
                _state = _storage.LoadCache();
                UpdateTrayFromState();
                _flyout?.UpdateState(_state, false);
            }),
            onSettingsChanged: () => Dispatcher.Invoke(() =>
            {
                var latest = _storage.LoadSettings();
                _settings = latest;
                _flyout?.ApplyExternalSettings(latest);
                _tray?.SetGlobalHotkeyEnabled(latest.EnableGlobalHotkey);
                UpdateTrayFromState();
            }));

        UpdateTrayFromState();

        if (!startMinimized)
        {
            _flyout.ShowFlyout();
        }
        else
        {
            Win32Native.TrimMemory();
        }

        _tickTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _tickTimer.Tick += OnMinuteTick;
        _tickTimer.Start();

        await RefreshAllAsync(forceDocs: false);

        if (_settings.AutoCheckUpdatesOnStartup)
            _ = CheckForUpdatesAsync(manual: false);

        if (!_flyout.IsVisible)
            Win32Native.TrimMemory();
    }

    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_appCts is null) return;
        try
        {
            var update = await _updater.CheckForUpdateAsync(_settings, ct: _appCts.Token);
            if (update is null)
            {
                if (manual)
                    Dispatcher.Invoke(() => _flyout?.ShowToastPublic(LocalizationService.Tf(_settings.Language, "tray.up_to_date", AppUpdateService.GetCurrentAppVersion())));
                return;
            }

            _pendingUpdate = update;
            if (_settings.AutoInstallUpdates && !manual)
            {
                await ApplyPendingUpdateAsync();
                return;
            }

            Dispatcher.Invoke(() => _flyout?.SetAvailableUpdate(update));
        }
        catch
        {
            if (manual)
                Dispatcher.Invoke(() => _flyout?.ShowToastPublic(LocalizationService.T(_settings.Language, "update.download_failed")));
        }
    }

    private async Task ApplyPendingUpdateAsync()
    {
        if (_pendingUpdate is null || _appCts is null || _isDownloadingUpdate) return;
        _isDownloadingUpdate = true;
        try
        {
            var update = _pendingUpdate;
            Dispatcher.Invoke(() => _flyout?.ShowToastPublic(LocalizationService.Tf(_settings.Language, "update.downloading_ver", update.LatestVersion)));

            var setupPath = await _updater.DownloadUpdateInstallerAsync(update, ct: _appCts.Token);
            if (string.IsNullOrWhiteSpace(setupPath))
            {
                Dispatcher.Invoke(() => _flyout?.ShowToastPublic(LocalizationService.T(_settings.Language, "update.download_failed")));
                return;
            }

            if (AppUpdateService.LaunchSilentUpdate(setupPath, relaunchTray: true, relaunchDesktop: false))
            {
                Dispatcher.Invoke(() => Shutdown(0));
            }
        }
        catch
        {
            Dispatcher.Invoke(() => _flyout?.ShowToastPublic(LocalizationService.T(_settings.Language, "update.download_failed")));
        }
        finally
        {
            _isDownloadingUpdate = false;
        }
    }

    private void StartActivationListener(CancellationToken ct)
    {
        Task.Run(() =>
        {
            var handles = new[] { _activateEvent!, ct.WaitHandle };
            while (!ct.IsCancellationRequested)
            {
                int idx = WaitHandle.WaitAny(handles);
                if (idx == 0)
                {
                    Dispatcher.Invoke(() => _flyout?.ShowFlyout());
                }
                else break;
            }
        }, ct);
    }

    private void OnMinuteTick(object? sender, EventArgs e)
    {
        _minutesSinceLastCliRefresh++;
        UpdateTrayFromState();

        if (_flyout?.IsVisible == true)
            _flyout.UpdateState(_state, _refreshInProgress);

        if (_settings.RefreshIntervalMinutes > 0 && _minutesSinceLastCliRefresh >= _settings.RefreshIntervalMinutes)
        {
            _ = RefreshAllAsync(forceDocs: false);
        }
    }

    private async Task RefreshAllAsync(bool forceDocs)
    {
        if (_refreshInProgress || _appCts is null) return;
        _refreshInProgress = true;
        _minutesSinceLastCliRefresh = 0;
        _flyout?.SetRefreshing(true);

        try
        {
            await _coordinator.RefreshAllAsync(_state, forceDocs, _appCts.Token);
            UpdateTrayFromState();
            _flyout?.UpdateState(_state, false);
        }
        catch
        {
            _flyout?.SetRefreshing(false);
        }
        finally
        {
            _refreshInProgress = false;
            if (_flyout?.IsVisible != true)
                Win32Native.TrimMemory();
        }
    }

    private void UpdateTrayFromState()
    {
        if (_tray is null) return;
        var res = TrayMetricResolver.Resolve(_state.Usage, _settings);
        _tray.UpdateQuotaStatus(res.Percent, res.SourceMode, res.Tooltip);
    }

    private async Task RunSelfTestAsync()
    {
        try
        {
            var storage = new SettingsAndStartupService();
            var cli = new AgyCliService();
            var coordinator = new HudStateCoordinator(storage, cli);
            var state = storage.LoadCache();

            await coordinator.RefreshAllAsync(state, forceDocs: true);

            using var proc = Process.GetCurrentProcess();
            var report = new
            {
                ok = state.Usage.Groups.Count > 0 && state.Usage.AvailableModels.Count > 0 && state.Catalog.Count > 0,
                cliPath = cli.FindAgyExecutable(),
                cliVersion = state.Usage.InstalledCliVersion,
                errorMessage = state.Usage.ErrorMessage,
                quotaGroups = state.Usage.Groups.Select(g => new
                {
                    g.Name,
                    buckets = g.Buckets.Select(b => new { b.Id, b.Window, b.RemainingPercent, b.HasActiveReset })
                }),
                remainingCredits = state.Usage.RemainingCredits,
                availableModelsCount = state.Usage.AvailableModels.Count,
                catalogCount = state.Catalog.Count,
                unlockedCatalogCount = state.Catalog.Count(c => c.IsUnlockedOnAccount),
                historyPointsCount = storage.LoadHistory().Points.Count,
                pricingFetchedAtUtc = state.PricingFetchedAtUtc,
                plansCount = state.Plans.Count,
                releases = state.Releases,
                cachePath = storage.CachePath,
                historyPath = storage.HistoryPath,
                workingSetMB = Math.Round(proc.WorkingSet64 / (1024.0 * 1024.0), 2),
                privateMB = Math.Round(proc.PrivateMemorySize64 / (1024.0 * 1024.0), 2)
            };

            var outFile = Path.Combine(storage.DataDirectory, "selftest.json");
            File.WriteAllText(outFile, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            Shutdown(report.ok ? 0 : 1);
        }
        catch (Exception ex)
        {
            try
            {
                var dir = SettingsAndStartupService.ResolveSharedDataDirectory();
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "selftest-error.txt"), ex.ToString());
            }
            catch { }
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tickTimer?.Stop();
        _watcher?.Dispose();
        _appCts?.Cancel();
        _flyout?.AllowClose();
        _tray?.Dispose();
        _activateEvent?.Dispose();
        _mutex?.Dispose();
        _appCts?.Dispose();
        base.OnExit(e);
    }
}
