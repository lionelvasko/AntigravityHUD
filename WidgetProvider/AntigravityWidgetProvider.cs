using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using AntigravityHUD.Models;
using AntigravityHUD.Services;
using Microsoft.Windows.Widgets.Providers;

namespace AntigravityHUD.WidgetProvider;

[ComVisible(true)]
[ComDefaultInterface(typeof(IWidgetProvider))]
[Guid("7B4D91E2-8C43-4F2A-9B18-5E2A7F3C9D41")]
public sealed class AntigravityWidgetProvider : IWidgetProvider
{
    private const string WidgetDefinitionId = "Antigravity_Dashboard";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly object SyncLock = new();
    private static readonly HashSet<string> ActiveWidgetIds = new(StringComparer.Ordinal);
    private static readonly HashSet<string> KnownWidgetIds = new(StringComparer.Ordinal);
    private static readonly AgyCliService Cli = new();
    private static readonly DocsSyncService Docs = new();
    private static readonly string TemplateJson = DashboardAdaptiveCard.BuildTemplateJson();

    private static CachedState _cachedState = new();
    private static bool _recovered;
    private static bool _refreshInFlight;
    private static Timer? _periodicTimer;

    [DllImport("psapi.dll")]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    public AntigravityWidgetProvider()
    {
        RecoverRunningWidgets();
    }

    public static string GetSharedCachePath()
    {
        // Bypass MSIX LocalApplicationData redirection by resolving UserProfile\AppData\Local directly
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            var realLocal = Path.Combine(userProfile, "AppData", "Local", "AntigravityHUD", "cache.json");
            if (File.Exists(realLocal) || Directory.Exists(Path.GetDirectoryName(realLocal)))
                return realLocal;
        }
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AntigravityHUD",
            "cache.json");
    }

    public static CachedState LoadSharedCache()
    {
        try
        {
            var path = GetSharedCachePath();
            if (File.Exists(path))
            {
                var parsed = JsonSerializer.Deserialize<CachedState>(File.ReadAllText(path), JsonOpts);
                if (parsed is not null) return parsed;
            }
        }
        catch { }
        return new CachedState();
    }

    private static void SaveSharedCache(CachedState state)
    {
        try
        {
            var path = GetSharedCachePath();
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var tmp = path + ".widget.tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(state, JsonOpts));
            File.Move(tmp, path, overwrite: true);
        }
        catch { }
    }

    private static void RecoverRunningWidgets()
    {
        lock (SyncLock)
        {
            if (_recovered) return;
            _recovered = true;
            _cachedState = LoadSharedCache();
        }

        try
        {
            var infos = WidgetManager.GetDefault().GetWidgetInfos();
            if (infos is null) return;

            lock (SyncLock)
            {
                foreach (var info in infos)
                {
                    if (info.WidgetContext.DefinitionId == WidgetDefinitionId)
                    {
                        KnownWidgetIds.Add(info.WidgetContext.Id);
                        if (info.WidgetContext.IsActive)
                            ActiveWidgetIds.Add(info.WidgetContext.Id);
                    }
                }
            }
            EnsureTimerState();
        }
        catch { }
    }

    public void CreateWidget(WidgetContext widgetContext)
    {
        lock (SyncLock)
        {
            KnownWidgetIds.Add(widgetContext.Id);
            if (widgetContext.IsActive)
                ActiveWidgetIds.Add(widgetContext.Id);
            _cachedState = LoadSharedCache();
        }

        PushUpdate(widgetContext.Id, _cachedState);
        EnsureTimerState();
        TriggerBackgroundRefreshIfNeeded(force: IsCacheStale(_cachedState));
    }

    public void DeleteWidget(string widgetId, string customState)
    {
        lock (SyncLock)
        {
            KnownWidgetIds.Remove(widgetId);
            ActiveWidgetIds.Remove(widgetId);
        }
        EnsureTimerState();
        TrimWorkingSet();
    }

    public void Activate(WidgetContext widgetContext)
    {
        lock (SyncLock)
        {
            KnownWidgetIds.Add(widgetContext.Id);
            ActiveWidgetIds.Add(widgetContext.Id);
            _cachedState = LoadSharedCache();
        }

        PushUpdate(widgetContext.Id, _cachedState);
        EnsureTimerState();
        TriggerBackgroundRefreshIfNeeded(force: IsCacheStale(_cachedState));
    }

    public void Deactivate(string widgetId)
    {
        lock (SyncLock)
        {
            ActiveWidgetIds.Remove(widgetId);
        }
        EnsureTimerState();
        TrimWorkingSet();
    }

    public void OnWidgetContextChanged(WidgetContextChangedArgs contextChangedArgs)
    {
        // Template uses $host.widgetSize so pushing current data cleanly re-evaluates layout
        CachedState snap;
        lock (SyncLock) { snap = _cachedState; }
        PushUpdate(contextChangedArgs.WidgetContext.Id, snap);
    }

    public void OnActionInvoked(WidgetActionInvokedArgs actionInvokedArgs)
    {
        var verb = actionInvokedArgs.Verb;
        if (string.Equals(verb, "refresh", StringComparison.OrdinalIgnoreCase))
        {
            TriggerBackgroundRefreshIfNeeded(force: true);
        }
        else if (string.Equals(verb, "openHud", StringComparison.OrdinalIgnoreCase))
        {
            LaunchTrayHud();
        }
    }

    private static bool IsCacheStale(CachedState state)
    {
        if (state.Usage.Groups.Count == 0) return true;
        return (DateTimeOffset.UtcNow - state.Usage.FetchedAtUtc).TotalMinutes >= 4;
    }

    private static void EnsureTimerState()
    {
        lock (SyncLock)
        {
            if (ActiveWidgetIds.Count > 0)
            {
                _periodicTimer ??= new Timer(_ => TriggerBackgroundRefreshIfNeeded(force: false),
                    null,
                    TimeSpan.FromMinutes(5),
                    TimeSpan.FromMinutes(5));
            }
            else if (_periodicTimer is not null)
            {
                _periodicTimer.Dispose();
                _periodicTimer = null;
            }
        }
    }

    private static void TriggerBackgroundRefreshIfNeeded(bool force)
    {
        lock (SyncLock)
        {
            if (_refreshInFlight) return;
            if (!force && !IsCacheStale(_cachedState)) return;
            _refreshInFlight = true;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                var state = LoadSharedCache();
                var usage = await Cli.FetchUsageSnapshotAsync();
                state.Usage = usage;
                Docs.RefreshCatalogUnlockFlags(state);

                bool needDocs = force ||
                                !state.DocsFetchedAtUtc.HasValue ||
                                (DateTimeOffset.UtcNow - state.DocsFetchedAtUtc.Value).TotalHours >= 6 ||
                                state.Catalog.Count == 0;
                if (needDocs)
                {
                    await Docs.SyncLiveDocsAsync(state, force: force);
                }

                SaveSharedCache(state);

                string[] targets;
                lock (SyncLock)
                {
                    _cachedState = state;
                    targets = ActiveWidgetIds.Count > 0
                        ? [.. ActiveWidgetIds]
                        : [.. KnownWidgetIds];
                }

                foreach (var id in targets)
                    PushUpdate(id, state);
            }
            catch { }
            finally
            {
                lock (SyncLock) { _refreshInFlight = false; }
                TrimWorkingSet();
            }
        });
    }

    private static void PushUpdate(string widgetId, CachedState state)
    {
        try
        {
            var opts = new WidgetUpdateRequestOptions(widgetId)
            {
                Template = TemplateJson,
                Data = DashboardAdaptiveCard.BuildDataJson(state)
            };
            WidgetManager.GetDefault().UpdateWidget(opts);
        }
        catch { }
    }

    public static void LaunchTrayHud()
    {
        try
        {
            var baseDir = AppContext.BaseDirectory;
            string[] candidates =
            [
                Path.GetFullPath(Path.Combine(baseDir, "..", "dist", "AntigravityHUD.exe")),
                @"D:\AntigravityHUD\dist\AntigravityHUD.exe"
            ];

            foreach (var exe in candidates)
            {
                if (File.Exists(exe))
                {
                    Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
                    return;
                }
            }
        }
        catch { }
    }

    private static void TrimWorkingSet()
    {
        try
        {
            GC.Collect(1, GCCollectionMode.Optimized, blocking: false);
            using var proc = Process.GetCurrentProcess();
            EmptyWorkingSet(proc.Handle);
        }
        catch { }
    }
}
