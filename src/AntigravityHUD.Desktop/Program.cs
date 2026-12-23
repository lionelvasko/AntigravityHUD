using System.IO;
using System.Text.Json;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT;

namespace AntigravityHUD.Desktop;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Any(a => a.Equals("--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            return RunSelfTest();
        }

        ComWrappersSupport.InitializeComWrappers();

        using var mutex = new Mutex(initiallyOwned: true, HudStateCoordinator.DesktopMutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            try
            {
                using var evt = EventWaitHandle.OpenExisting(HudStateCoordinator.DesktopActivateEventName);
                evt.Set();
            }
            catch { }
            return 0;
        }

        Application.Start(_ =>
        {
            var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });

        return 0;
    }

    private static int RunSelfTest()
    {
        try
        {
            var storage = new SettingsAndStartupService();
            var settings = storage.LoadSettings();
            var state = storage.LoadCache();
            var history = storage.LoadHistory();

            if (state.Usage.Groups.Count == 0 || state.Catalog.Count == 0)
            {
                var coordinator = new HudStateCoordinator(storage);
                history = coordinator.RefreshAllAsync(state, forceDocs: true).GetAwaiter().GetResult();
            }

            var gauges = ChartDataBuilder.BuildQuotaGauges(state, settings);
            var trends24h = ChartDataBuilder.BuildTrendSeries(history, state, TimeSpan.FromHours(24));
            var trends7d = ChartDataBuilder.BuildTrendSeries(history, state, TimeSpan.FromDays(7));
            var costBars = ChartDataBuilder.BuildModelCostBars(state, settings, "Blended");
            var effortItems = ChartDataBuilder.BuildEffortVisualItems();

            bool ok = state.Catalog.Count > 0 &&
                      effortItems.Count == 5 &&
                      (gauges.Count > 0 || state.Usage.Groups.Count == 0);

            var report = new
            {
                ok,
                dataDirectory = storage.DataDirectory,
                cliVersion = state.Usage.InstalledCliVersion,
                errorMessage = state.Usage.ErrorMessage,
                gaugesCount = gauges.Count,
                trends24hSeriesCount = trends24h.Count,
                trends7dSeriesCount = trends7d.Count,
                historyPointsCount = history.Points.Count,
                costBarsCount = costBars.Count,
                effortItemsCount = effortItems.Count,
                catalogCount = state.Catalog.Count,
                plansCount = state.Plans.Count
            };

            var outFile = Path.Combine(storage.DataDirectory, "desktop-selftest.json");
            File.WriteAllText(outFile, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            return ok ? 0 : 1;
        }
        catch (Exception ex)
        {
            try
            {
                var dir = SettingsAndStartupService.ResolveSharedDataDirectory();
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "desktop-selftest-error.txt"), ex.ToString());
            }
            catch { }
            return 1;
        }
    }
}
