using System.Runtime.InteropServices;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Native;
using AntigravityHUD.Shared.Services;
using Microsoft.Windows.Widgets.Providers;

namespace AntigravityHUD.WidgetProvider;

[ComVisible(true)]
[ComDefaultInterface(typeof(IWidgetProvider))]
[Guid("7B4D91E2-8C43-4F2A-9B18-5E2A7F3C9D41")]
public sealed class AntigravityWidgetProvider : IWidgetProvider
{
    private const string WidgetDefinitionId = "Antigravity_Dashboard";

    private static readonly object SyncLock = new();
    private static readonly HashSet<string> ActiveWidgetIds = new(StringComparer.Ordinal);
    private static readonly HashSet<string> KnownWidgetIds = new(StringComparer.Ordinal);
    private static readonly SettingsAndStartupService Storage = new();
    private static readonly HudStateCoordinator Coordinator = new(Storage);
    private static readonly string TemplateJson = DashboardAdaptiveCard.BuildTemplateJson();

    private static CachedState _cachedState = new();
    private static bool _recovered;
    private static bool _refreshInFlight;
    private static Timer? _periodicTimer;

    public AntigravityWidgetProvider()
    {
        RecoverRunningWidgets();
    }

    public static string GetSharedCachePath() => Storage.CachePath;

    public static CachedState LoadSharedCache() => Storage.LoadCache();

    private static void RecoverRunningWidgets()
    {
        lock (SyncLock)
        {
            if (_recovered) return;
            _recovered = true;
            _cachedState = Storage.LoadCache();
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
            _cachedState = Storage.LoadCache();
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
        Win32Native.TrimMemory();
    }

    public void Activate(WidgetContext widgetContext)
    {
        lock (SyncLock)
        {
            KnownWidgetIds.Add(widgetContext.Id);
            ActiveWidgetIds.Add(widgetContext.Id);
            _cachedState = Storage.LoadCache();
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
        Win32Native.TrimMemory();
    }

    public void OnWidgetContextChanged(WidgetContextChangedArgs contextChangedArgs)
    {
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
            if (!HudStateCoordinator.LaunchOrFocusDesktop())
                HudStateCoordinator.LaunchOrFocusTray();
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
                var state = Storage.LoadCache();
                await Coordinator.RefreshAllAsync(state, forceDocs: force);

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
                Win32Native.TrimMemory();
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
}
