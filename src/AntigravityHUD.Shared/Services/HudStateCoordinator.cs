using System.Diagnostics;
using System.IO;
using System.Threading;
using AntigravityHUD.Shared.Models;

namespace AntigravityHUD.Shared.Services;

public sealed class HudStateCoordinator
{
    public const string TrayMutexName = @"Local\AntigravityHUD_SingleInstance_v1";
    public const string TrayActivateEventName = @"Local\AntigravityHUD_Activate_v1";
    public const string DesktopMutexName = @"Local\AntigravityHUD_Desktop_SingleInstance_v1";
    public const string DesktopActivateEventName = @"Local\AntigravityHUD_Desktop_Activate_v1";

    private readonly SettingsAndStartupService _storage;
    private readonly AgyCliService _cli;
    private readonly DocsSyncService _docs;

    public HudStateCoordinator(
        SettingsAndStartupService storage,
        AgyCliService? cli = null,
        DocsSyncService? docs = null)
    {
        _storage = storage;
        _cli = cli ?? new AgyCliService();
        _docs = docs ?? new DocsSyncService();
    }

    public async Task<QuotaHistoryStore> RefreshAllAsync(
        CachedState state,
        bool forceDocs,
        CancellationToken ct = default)
    {
        var usageTask = _cli.FetchUsageSnapshotAsync(ct);

        bool shouldSyncDocs = forceDocs ||
                              !state.DocsFetchedAtUtc.HasValue ||
                              (DateTimeOffset.UtcNow - state.DocsFetchedAtUtc.Value).TotalHours >= 6 ||
                              state.Catalog.Count == 0;

        var usage = await usageTask;
        state.Usage = usage;
        _docs.RefreshCatalogUnlockFlags(state);

        if (shouldSyncDocs)
        {
            await _docs.SyncLiveDocsAsync(state, forceDocs, ct);
        }

        _storage.SaveCache(state);
        return _storage.RecordUsageSnapshot(usage);
    }

    public static bool LaunchOrFocusDesktop()
    {
        try
        {
            using var evt = EventWaitHandle.OpenExisting(DesktopActivateEventName);
            evt.Set();
            return true;
        }
        catch { }

        var exe = FindDesktopExecutable();
        if (string.IsNullOrWhiteSpace(exe)) return false;

        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool LaunchOrFocusTray()
    {
        try
        {
            using var evt = EventWaitHandle.OpenExisting(TrayActivateEventName);
            evt.Set();
            return true;
        }
        catch { }

        var exe = FindTrayExecutable();
        if (string.IsNullOrWhiteSpace(exe)) return false;

        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string? FindDesktopExecutable()
    {
        var baseDir = AppContext.BaseDirectory;
        var installedDir = InstallManifestService.GetInstalledDirectory();
        var candidates = new List<string>
        {
            Path.Combine(baseDir, "AntigravityHUD.Desktop.exe"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "desktop", "AntigravityHUD.Desktop.exe"))
        };
        if (!string.IsNullOrWhiteSpace(installedDir))
            candidates.Add(Path.Combine(installedDir, "desktop", "AntigravityHUD.Desktop.exe"));

        candidates.AddRange([
            Path.GetFullPath(Path.Combine(baseDir, "..", "dist-desktop", "AntigravityHUD.Desktop.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "dist-desktop", "AntigravityHUD.Desktop.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "dist-desktop", "AntigravityHUD.Desktop.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "AntigravityHUD.Desktop", "bin", "Release", "net11.0-windows10.0.22621.0", "win-x64", "AntigravityHUD.Desktop.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "AntigravityHUD.Desktop", "bin", "Debug", "net11.0-windows10.0.22621.0", "win-x64", "AntigravityHUD.Desktop.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "AntigravityHUD.Desktop", "bin", "x64", "Release", "net11.0-windows10.0.22621.0", "win-x64", "AntigravityHUD.Desktop.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "AntigravityHUD.Desktop", "bin", "x64", "Debug", "net11.0-windows10.0.22621.0", "win-x64", "AntigravityHUD.Desktop.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "src", "AntigravityHUD.Desktop", "bin", "Release", "net11.0-windows10.0.22621.0", "win-x64", "AntigravityHUD.Desktop.exe")),
            @"D:\AntigravityHUD\dist-desktop\AntigravityHUD.Desktop.exe",
            @"D:\AntigravityHUD\dist\AntigravityHUD.Desktop.exe"
        ]);

        return candidates.FirstOrDefault(File.Exists);
    }

    public static string? FindTrayExecutable()
    {
        var baseDir = AppContext.BaseDirectory;
        var installedDir = InstallManifestService.GetInstalledDirectory();
        var candidates = new List<string>
        {
            Path.Combine(baseDir, "AntigravityHUD.exe"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "tray", "AntigravityHUD.exe"))
        };
        if (!string.IsNullOrWhiteSpace(installedDir))
            candidates.Add(Path.Combine(installedDir, "tray", "AntigravityHUD.exe"));

        candidates.AddRange([
            Path.GetFullPath(Path.Combine(baseDir, "..", "dist", "AntigravityHUD.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "dist", "AntigravityHUD.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "dist", "AntigravityHUD.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "AntigravityHUD.Tray", "bin", "Release", "net11.0-windows", "win-x64", "AntigravityHUD.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "AntigravityHUD.Tray", "bin", "Debug", "net11.0-windows", "win-x64", "AntigravityHUD.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "AntigravityHUD.Tray", "bin", "x64", "Release", "net11.0-windows", "win-x64", "AntigravityHUD.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "src", "AntigravityHUD.Tray", "bin", "Release", "net11.0-windows", "win-x64", "AntigravityHUD.exe")),
            @"D:\AntigravityHUD\dist\AntigravityHUD.exe"
        ]);

        return candidates.FirstOrDefault(File.Exists);
    }

    public static IDisposable StartCrossProcessWatcher(
        string dataDirectory,
        Action onCacheOrHistoryChanged,
        Action onSettingsChanged)
    {
        Directory.CreateDirectory(dataDirectory);
        return new DebouncedDataWatcher(dataDirectory, onCacheOrHistoryChanged, onSettingsChanged);
    }

    private sealed class DebouncedDataWatcher : IDisposable
    {
        private readonly FileSystemWatcher _watcher;
        private readonly Timer _cacheTimer;
        private readonly Timer _settingsTimer;
        private bool _disposed;

        public DebouncedDataWatcher(
            string dir,
            Action onCacheOrHistoryChanged,
            Action onSettingsChanged)
        {
            _cacheTimer = new Timer(_ =>
            {
                if (!_disposed) onCacheOrHistoryChanged();
            }, null, Timeout.Infinite, Timeout.Infinite);

            _settingsTimer = new Timer(_ =>
            {
                if (!_disposed) onSettingsChanged();
            }, null, Timeout.Infinite, Timeout.Infinite);

            _watcher = new FileSystemWatcher(dir, "*.json")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
                IncludeSubdirectories = false,
                EnableRaisingEvents = true
            };

            _watcher.Changed += OnFileEvent;
            _watcher.Created += OnFileEvent;
            _watcher.Renamed += OnRenamedEvent;
        }

        private void OnFileEvent(object sender, FileSystemEventArgs e) =>
            HandleName(Path.GetFileName(e.FullPath));

        private void OnRenamedEvent(object sender, RenamedEventArgs e) =>
            HandleName(Path.GetFileName(e.FullPath));

        private void HandleName(string name)
        {
            if (_disposed) return;

            if (name.Equals("cache.json", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("history.json", StringComparison.OrdinalIgnoreCase))
            {
                _cacheTimer.Change(300, Timeout.Infinite);
            }
            else if (name.Equals("settings.json", StringComparison.OrdinalIgnoreCase))
            {
                _settingsTimer.Change(300, Timeout.Infinite);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            _cacheTimer.Dispose();
            _settingsTimer.Dispose();
        }
    }
}
