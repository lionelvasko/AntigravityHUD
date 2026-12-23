using System.Diagnostics;
using Windows.ApplicationModel.DataTransfer;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;

namespace AntigravityHUD.Desktop.Services;

public sealed class DesktopAppState : IDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private IDisposable? _watcher;
    private bool _refreshInProgress;

    public SettingsAndStartupService Storage { get; }
    public HudStateCoordinator Coordinator { get; }
    public AgyCliService Cli { get; }
    public AppUpdateService Updater { get; }

    public UserSettings Settings { get; private set; }
    public CachedState Cache { get; private set; }
    public QuotaHistoryStore History { get; private set; }
    public AppUpdateInfo? AvailableUpdate { get; private set; }
    public bool IsCheckingUpdate { get; private set; }
    public bool IsDownloadingUpdate { get; private set; }
    public string UpdateStatusText { get; private set; } = "";
    public bool IsRefreshing => _refreshInProgress;

    public event Action? StateUpdated;
    public event Action? ThemeChanged;
    public event Action<string>? ToastRequested;
    public event Action<string>? NavigateRequested;

    public DesktopAppState()
    {
        Storage = new SettingsAndStartupService();
        Cli = new AgyCliService();
        Updater = new AppUpdateService();
        Coordinator = new HudStateCoordinator(Storage, Cli);
        Settings = Storage.LoadSettings();
        Cache = Storage.LoadCache();
        History = Storage.LoadHistory();
    }

    public void StartWatcher(Action<Action> dispatch)
    {
        _watcher = HudStateCoordinator.StartCrossProcessWatcher(
            Storage.DataDirectory,
            onCacheOrHistoryChanged: () => dispatch(() =>
            {
                if (_refreshInProgress) return;
                Cache = Storage.LoadCache();
                History = Storage.LoadHistory();
                StateUpdated?.Invoke();
            }),
            onSettingsChanged: () => dispatch(() =>
            {
                Settings = Storage.LoadSettings();
                ThemeChanged?.Invoke();
                StateUpdated?.Invoke();
            }));
    }

    public async Task RefreshAsync(bool forceDocs)
    {
        if (_refreshInProgress) return;
        _refreshInProgress = true;
        StateUpdated?.Invoke();

        try
        {
            History = await Coordinator.RefreshAllAsync(Cache, forceDocs, _cts.Token);
        }
        catch
        {
            // Keep existing cached data on error
        }
        finally
        {
            _refreshInProgress = false;
            StateUpdated?.Invoke();
        }
    }

    public void SaveSettings()
    {
        Storage.SaveSettings(Settings);
        ThemeChanged?.Invoke();
        StateUpdated?.Invoke();
    }

    public async Task<bool> CheckForUpdatesAsync(bool manual)
    {
        if (IsCheckingUpdate) return false;
        IsCheckingUpdate = true;
        if (manual) UpdateStatusText = "Frissítések ellenőrzése...";
        StateUpdated?.Invoke();

        try
        {
            var update = await Updater.CheckForUpdateAsync(Settings, ct: _cts.Token);
            AvailableUpdate = update;

            if (update is not null)
            {
                UpdateStatusText = $"Új verzió elérhető: v{update.LatestVersion}";
                return true;
            }

            UpdateStatusText = manual
                ? $"A legfrissebb verziót használod (v{AppUpdateService.GetCurrentAppVersion()})."
                : "";
            return false;
        }
        finally
        {
            IsCheckingUpdate = false;
            StateUpdated?.Invoke();
        }
    }

    public async Task<bool> DownloadAndApplyUpdateAsync(Action onBeforeExit)
    {
        if (AvailableUpdate is null || IsDownloadingUpdate) return false;
        IsDownloadingUpdate = true;
        UpdateStatusText = $"Frissítés letöltése (v{AvailableUpdate.LatestVersion})...";
        ToastRequested?.Invoke(UpdateStatusText);
        StateUpdated?.Invoke();

        try
        {
            var setupPath = await Updater.DownloadUpdateInstallerAsync(AvailableUpdate, ct: _cts.Token);
            if (string.IsNullOrWhiteSpace(setupPath))
            {
                UpdateStatusText = "Nem sikerült letölteni vagy ellenőrizni a frissítést.";
                ToastRequested?.Invoke(UpdateStatusText);
                return false;
            }

            if (AppUpdateService.LaunchSilentUpdate(setupPath, relaunchTray: false, relaunchDesktop: true))
            {
                onBeforeExit();
                return true;
            }

            UpdateStatusText = "Nem sikerült elindítani a frissítőt.";
            return false;
        }
        finally
        {
            IsDownloadingUpdate = false;
            StateUpdated?.Invoke();
        }
    }

    public void RequestNavigate(string tag) => NavigateRequested?.Invoke(tag);

    public void CopyText(string text, string? toast = null)
    {
        try
        {
            var dp = new DataPackage();
            dp.SetText(text);
            Clipboard.SetContent(dp);
            ToastRequested?.Invoke(toast ?? $"Másolva: {text}");
        }
        catch
        {
            ToastRequested?.Invoke("Nem sikerült a vágólapra másolni.");
        }
    }

    public static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch { }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _watcher?.Dispose();
        _cts.Dispose();
    }
}
