using System.Diagnostics;
using System.IO;
using Windows.ApplicationModel.DataTransfer;
using AntigravityHUD.Shared.Formatting;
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
    public string Lang => LocalizationService.NormalizeLanguage(Settings.Language);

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
        if (manual) UpdateStatusText = LocalizationService.T(Lang, "banner.checking");
        StateUpdated?.Invoke();

        try
        {
            var update = await Updater.CheckForUpdateAsync(Settings, ct: _cts.Token);
            AvailableUpdate = update;

            if (update is not null)
            {
                UpdateStatusText = LocalizationService.Tf(Lang, "update.available_title", update.LatestVersion);
                return true;
            }

            UpdateStatusText = manual
                ? LocalizationService.Tf(Lang, "update.up_to_date", AppUpdateService.GetCurrentAppVersion())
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
        UpdateStatusText = LocalizationService.Tf(Lang, "update.downloading_ver", AvailableUpdate.LatestVersion);
        ToastRequested?.Invoke(UpdateStatusText);
        StateUpdated?.Invoke();

        try
        {
            var setupPath = await Updater.DownloadUpdateInstallerAsync(AvailableUpdate, ct: _cts.Token);
            if (string.IsNullOrWhiteSpace(setupPath))
            {
                UpdateStatusText = LocalizationService.T(Lang, "update.download_verify_failed");
                ToastRequested?.Invoke(UpdateStatusText);
                return false;
            }

            if (AppUpdateService.LaunchSilentUpdate(setupPath, relaunchTray: false, relaunchDesktop: true))
            {
                onBeforeExit();
                return true;
            }

            UpdateStatusText = LocalizationService.T(Lang, "update.launch_failed");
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
            ToastRequested?.Invoke(toast ?? $"{LocalizationService.T(Lang, "models.copied_prefix")}{text}");
        }
        catch
        {
            ToastRequested?.Invoke(LocalizationService.T(Lang, "toast.copy_failed"));
        }
    }

    public static void OpenUrl(string url)
    {
        if (!HudFormatters.TryValidateExternalHttpsUrl(url, out var uri))
            return;

        try
        {
            Process.Start(new ProcessStartInfo(uri!.AbsoluteUri) { UseShellExecute = true });
        }
        catch { }
    }

    public static void OpenDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            var fullPath = Path.GetFullPath(path);
            if (!Directory.Exists(fullPath))
                return;

            var psi = new ProcessStartInfo
            {
                FileName = "explorer.exe",
                UseShellExecute = false
            };
            psi.ArgumentList.Add(fullPath);
            Process.Start(psi);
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
