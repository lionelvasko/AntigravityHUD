using System.IO;
using System.Text.Json;
using AntigravityHUD.Models;
using AntigravityHUD.Services;
using Microsoft.Windows.Widgets.Providers;

namespace AntigravityHUD.WidgetProvider;

public static class Program
{
    [MTAThread]
    public static int Main(string[] args)
    {
        if (args.Any(a => a.Equals("--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            return RunSelfTest();
        }

        if (args.Length > 0 && args[0].Equals("-RegisterProcessAsComServer", StringComparison.OrdinalIgnoreCase))
        {
            WinRT.ComWrappersSupport.InitializeComWrappers();
            using var manager = RegistrationManager<AntigravityWidgetProvider>.RegisterProvider();

            // Keep alive while Windows Widgets Host holds references
            using var disposedEvent = manager.GetDisposedEvent();
            disposedEvent.WaitOne();
            return 0;
        }

        AntigravityWidgetProvider.LaunchTrayHud();
        return 0;
    }

    private static int RunSelfTest()
    {
        try
        {
            var state = AntigravityWidgetProvider.LoadSharedCache();
            if (state.Usage.Groups.Count == 0 || state.Catalog.Count == 0)
            {
                var cli = new AgyCliService();
                var docs = new DocsSyncService();
                state.Usage = cli.FetchUsageSnapshotAsync().GetAwaiter().GetResult();
                docs.SyncLiveDocsAsync(state, force: true).GetAwaiter().GetResult();
            }

            var templateJson = DashboardAdaptiveCard.BuildTemplateJson();
            var dataJson = DashboardAdaptiveCard.BuildDataJson(state);

            using var tDoc = JsonDocument.Parse(templateJson);
            using var dDoc = JsonDocument.Parse(dataJson);

            bool ok = tDoc.RootElement.TryGetProperty("type", out var typeEl) &&
                      typeEl.GetString() == "AdaptiveCard" &&
                      dDoc.RootElement.TryGetProperty("priceRows", out var rowsEl) &&
                      rowsEl.GetArrayLength() > 0 &&
                      dDoc.RootElement.TryGetProperty("gemini5hPct", out var g5El) &&
                      g5El.GetString() != "–";

            var outDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "AppData", "Local", "AntigravityHUD");
            Directory.CreateDirectory(outDir);

            var report = new
            {
                ok,
                cachePath = AntigravityWidgetProvider.GetSharedCachePath(),
                templateLength = templateJson.Length,
                dataLength = dataJson.Length,
                dataPreview = dDoc.RootElement
            };
            File.WriteAllText(
                Path.Combine(outDir, "widget-selftest.json"),
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));

            return ok ? 0 : 1;
        }
        catch (Exception ex)
        {
            try
            {
                var outDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "AppData", "Local", "AntigravityHUD");
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "widget-selftest-error.txt"), ex.ToString());
            }
            catch { }
            return 1;
        }
    }
}
