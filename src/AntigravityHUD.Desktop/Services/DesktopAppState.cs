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

    public UserSettings Settings { get; private set; }
    public CachedState Cache { get; private set; }
    public QuotaHistoryStore History { get; private set; }
    public bool IsRefreshing => _refreshInProgress;

    public event Action? StateUpdated;
    public event Action? ThemeChanged;
    public event Action<string>? ToastRequested;
    public event Action<string>? NavigateRequested;

    public DesktopAppState()
    {
        Storage = new SettingsAndStartupService();
        Cli = new AgyCliService();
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
