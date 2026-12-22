using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using AntigravityHUD.Models;
using AntigravityHUD.Native;
using AntigravityHUD.Services;
using AntigravityHUD.UI;

namespace AntigravityHUD;

public partial class App : Application
{
    private const string MutexName = @"Local\AntigravityHUD_SingleInstance_v1";
    private const string ActivateEventName = @"Local\AntigravityHUD_Activate_v1";

    private Mutex? _mutex;
    private EventWaitHandle? _activateEvent;
    private CancellationTokenSource? _appCts;

    private SettingsAndStartupService _storage = null!;
    private AgyCliService _cli = null!;
    private DocsSyncService _docs = null!;
    private UserSettings _settings = null!;
    private CachedState _state = null!;
    private TrayHostService? _tray;
    private FlyoutWindow? _flyout;
    private DispatcherTimer? _tickTimer;
    private bool _refreshInProgress;
    private int _minutesSinceLastCliRefresh;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var args = e.Args;
        if (args.Any(a => a.Equals("--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            await RunSelfTestAsync();
            return;
        }

        bool startMinimized = args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

        _mutex = new Mutex(initiallyOwned: true, MutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            try
            {
                using var evt = EventWaitHandle.OpenExisting(ActivateEventName);
                evt.Set();
            }
            catch { }
            Shutdown(0);
            return;
        }

        _appCts = new CancellationTokenSource();
        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
        StartActivationListener(_appCts.Token);

        _storage = new SettingsAndStartupService();
        _cli = new AgyCliService();
        _docs = new DocsSyncService();
        _settings = _storage.LoadSettings();
        _state = _storage.LoadCache();

        if (_state.Catalog.Count == 0 || _state.Plans.Count == 0)
        {
            _docs.RefreshCatalogUnlockFlags(_state);
            _ = _docs.SyncLiveDocsAsync(_state, force: false, _appCts.Token);
        }

        _tray = new TrayHostService(() => _storage.IsStartupEnabled());
        _tray.SetGlobalHotkeyEnabled(_settings.EnableGlobalHotkey);
        _tray.ToggleRequested += () => Dispatcher.Invoke(() => _flyout?.ToggleFlyout());
        _tray.RefreshRequested += () => Dispatcher.Invoke(() => _ = RefreshAllAsync(forceDocs: true));
        _tray.ToggleStartupRequested += () => Dispatcher.Invoke(() =>
        {
            bool next = !_storage.IsStartupEnabled();
            _storage.SetStartupEnabled(next);
            _flyout?.SyncStartupCheckbox();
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
        _flyout.SettingsChanged += () =>
        {
            _tray?.SetGlobalHotkeyEnabled(_settings.EnableGlobalHotkey);
            UpdateTrayFromState();
        };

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

        if (!_flyout.IsVisible)
            Win32Native.TrimMemory();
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
            var ct = _appCts.Token;
            var usageTask = _cli.FetchUsageSnapshotAsync(ct);

            bool shouldSyncDocs = forceDocs ||
                                  !_state.DocsFetchedAtUtc.HasValue ||
                                  (DateTimeOffset.UtcNow - _state.DocsFetchedAtUtc.Value).TotalHours >= 6 ||
                                  _state.Catalog.Count == 0;

            var usage = await usageTask;
            _state.Usage = usage;
            _docs.RefreshCatalogUnlockFlags(_state);

            if (shouldSyncDocs)
            {
                await _docs.SyncLiveDocsAsync(_state, forceDocs, ct);
            }

            _storage.SaveCache(_state);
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

        int? lowest = null;
        var tipLines = new List<string> { "Antigravity HUD" };

        foreach (var g in _state.Usage.Groups)
        {
            bool isGemini = g.Name.Contains("Gemini", StringComparison.OrdinalIgnoreCase);
            bool is3p = g.Name.Contains("Claude", StringComparison.OrdinalIgnoreCase) || !isGemini;

            if ((isGemini && !_settings.ShowGeminiQuotas) || (is3p && !_settings.ShowThirdPartyQuotas))
                continue;

            var shortName = isGemini ? "Gemini" : "Claude";
            var b5h = g.Buckets.FirstOrDefault(b => b.Window == "5h");
            var bW = g.Buckets.FirstOrDefault(b => b.Window == "weekly");

            var parts = new List<string>();
            if (b5h is not null)
            {
                parts.Add($"5ó: {b5h.RemainingPercent}%");
                lowest = !lowest.HasValue ? b5h.RemainingPercent : Math.Min(lowest.Value, b5h.RemainingPercent);
            }
            if (bW is not null)
            {
                parts.Add($"Heti: {bW.RemainingPercent}%");
                lowest = !lowest.HasValue ? bW.RemainingPercent : Math.Min(lowest.Value, bW.RemainingPercent);
            }

            if (parts.Count > 0)
                tipLines.Add($"{shortName} {string.Join(" | ", parts)}");
        }

        if (_state.Usage.Groups.Count == 0 && !string.IsNullOrWhiteSpace(_state.Usage.ErrorMessage))
        {
            tipLines.Add("CLI hiba – kattints a részletekért");
        }

        _tray.UpdateQuotaStatus(lowest, string.Join("\n", tipLines));
    }

    private async Task RunSelfTestAsync()
    {
        try
        {
            var storage = new SettingsAndStartupService();
            var cli = new AgyCliService();
            var docs = new DocsSyncService();
            var state = new CachedState();

            var usage = await cli.FetchUsageSnapshotAsync();
            state.Usage = usage;
            await docs.SyncLiveDocsAsync(state, force: true);
            storage.SaveCache(state);

            using var proc = Process.GetCurrentProcess();
            var report = new
            {
                ok = usage.Groups.Count > 0 && usage.AvailableModels.Count > 0 && state.Catalog.Count > 0,
                cliPath = cli.FindAgyExecutable(),
                cliVersion = usage.InstalledCliVersion,
                errorMessage = usage.ErrorMessage,
                quotaGroups = usage.Groups.Select(g => new
                {
                    g.Name,
                    buckets = g.Buckets.Select(b => new { b.Id, b.Window, b.RemainingPercent, b.HasActiveReset })
                }),
                remainingCredits = usage.RemainingCredits,
                availableModelsCount = usage.AvailableModels.Count,
                catalogCount = state.Catalog.Count,
                unlockedCatalogCount = state.Catalog.Count(c => c.IsUnlockedOnAccount),
                pricingFetchedAtUtc = state.PricingFetchedAtUtc,
                unlockedPricing = state.Catalog.Where(c => c.IsUnlockedOnAccount).Select(c => new
                {
                    c.Name,
                    c.InputPricePer1M,
                    c.OutputPricePer1M,
                    c.CacheReadPricePer1M,
                    c.BlendedPricePer1M,
                    c.RelativeQuotaMultiplier,
                    c.ThroughputLabel,
                    c.IsLivePriced
                }),
                plansCount = state.Plans.Count,
                releases = state.Releases,
                cachePath = storage.CachePath,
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
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AntigravityHUD");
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
        _appCts?.Cancel();
        _tray?.Dispose();
        _activateEvent?.Dispose();
        _mutex?.Dispose();
        _appCts?.Dispose();
        base.OnExit(e);
    }
}
