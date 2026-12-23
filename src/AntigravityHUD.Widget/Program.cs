using System.IO;
using System.Text.Json;
using AntigravityHUD.Shared.Services;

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

            using var disposedEvent = manager.GetDisposedEvent();
            disposedEvent.WaitOne();
            return 0;
        }

        if (!HudStateCoordinator.LaunchOrFocusDesktop())
            HudStateCoordinator.LaunchOrFocusTray();
        return 0;
    }

    private static int RunSelfTest()
    {
        try
        {
            var storage = new SettingsAndStartupService();
            var state = storage.LoadCache();
            if (state.Usage.Groups.Count == 0 || state.Catalog.Count == 0)
            {
                var coordinator = new HudStateCoordinator(storage);
                coordinator.RefreshAllAsync(state, forceDocs: true).GetAwaiter().GetResult();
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

            var report = new
            {
                ok,
                cachePath = storage.CachePath,
                templateLength = templateJson.Length,
                dataLength = dataJson.Length,
                dataPreview = dDoc.RootElement
            };
            File.WriteAllText(
                Path.Combine(storage.DataDirectory, "widget-selftest.json"),
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));

            return ok ? 0 : 1;
        }
        catch (Exception ex)
        {
            try
            {
                var dir = SettingsAndStartupService.ResolveSharedDataDirectory();
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "widget-selftest-error.txt"), ex.ToString());
            }
            catch { }
            return 1;
        }
    }
}
