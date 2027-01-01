using System.IO;
using System.Text.Json;
using AntigravityHUD.Shared.Services;
using Microsoft.Windows.Widgets.Providers;

namespace AntigravityHUD.WidgetProvider;

public static class Program
{
    private static readonly byte[] PngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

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
            var state = AntigravityWidgetProvider.LoadSharedCache();
            if (state.Usage.Groups.Count == 0 || state.Catalog.Count == 0)
            {
                var cli = new AgyCliService();
                var docs = new DocsSyncService();
                state.Usage = cli.FetchUsageSnapshotAsync().GetAwaiter().GetResult();
                docs.SyncLiveDocsAsync(state, force: true).GetAwaiter().GetResult();
            }

            bool allLangsOk = true;
            var langChecks = new List<object>();

            JsonElement? lastDataPreview = null;
            int lastTemplateLength = 0;
            int lastDataLength = 0;

            foreach (var lang in new[] { "hu", "en", "de" })
            {
                var templateJson = DashboardAdaptiveCard.BuildTemplateJson(lang);
                var dataJson = DashboardAdaptiveCard.BuildDataJson(state, lang);
                lastTemplateLength = templateJson.Length;
                lastDataLength = dataJson.Length;

                using var tDoc = JsonDocument.Parse(templateJson);
                using var dDoc = JsonDocument.Parse(dataJson);

                bool isCard = tDoc.RootElement.TryGetProperty("type", out var typeEl) &&
                              typeEl.GetString() == "AdaptiveCard";
                bool hasRows = dDoc.RootElement.TryGetProperty("priceRows", out var rowsEl) &&
                               rowsEl.GetArrayLength() is > 0 and <= 3;
                bool hasGemini = dDoc.RootElement.TryGetProperty("gemini5hPct", out var g5El) &&
                                 g5El.GetString() != "\u2013";
                bool noDuplicateHeader = !ContainsTextValue(tDoc.RootElement, "Antigravity HUD");
                bool noMojibake = !ContainsMojibake(templateJson) && !ContainsMojibake(dataJson);

                bool pngsOk = IsValidPngDataUri(dDoc.RootElement, "gemini5hRing") &&
                              IsValidPngDataUri(dDoc.RootElement, "geminiWeeklyRing") &&
                              IsValidPngDataUri(dDoc.RootElement, "claude5hRing") &&
                              IsValidPngDataUri(dDoc.RootElement, "claudeWeeklyRing") &&
                              IsValidPngDataUri(dDoc.RootElement, "statusDot");

                bool langOk = isCard && hasRows && hasGemini && noDuplicateHeader && noMojibake && pngsOk;
                allLangsOk &= langOk;

                langChecks.Add(new { lang, ok = langOk, isCard, hasRows, hasGemini, noDuplicateHeader, noMojibake, pngsOk, templateLength = templateJson.Length, dataLength = dataJson.Length });
                if (lang == "en") lastDataPreview = dDoc.RootElement.Clone();
            }

            bool extraPngsOk = IsValidRawDataUri(WidgetProgressBarRenderer.GetTransparentSpacerDataUri(6)) &&
                               IsValidRawDataUri(WidgetProgressBarRenderer.GetDotDataUri("gemini")) &&
                               IsValidRawDataUri(WidgetProgressBarRenderer.GetDotDataUri("claude"));

            bool ok = allLangsOk && extraPngsOk;

            var outDir = SettingsAndStartupService.ResolveSharedDataDirectory();
            Directory.CreateDirectory(outDir);

            var report = new
            {
                ok,
                cachePath = AntigravityWidgetProvider.GetSharedCachePath(),
                settingsPath = AntigravityWidgetProvider.GetSharedSettingsPath(),
                extraPngsOk,
                languages = langChecks,
                templateLength = lastTemplateLength,
                dataLength = lastDataLength,
                dataPreview = lastDataPreview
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
                var outDir = SettingsAndStartupService.ResolveSharedDataDirectory();
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "widget-selftest-error.txt"), ex.ToString());
            }
            catch { }
            return 1;
        }
    }

    private static readonly string[] MojibakeMarkers = ["\u00C3", "\u00C2\u00B7", "\u00E2\u20AC", "\u00E2\u2020", "\uFFFD"];

    private static bool ContainsMojibake(string text) =>
        MojibakeMarkers.Any(m => text.Contains(m, StringComparison.Ordinal));

    private static bool ContainsTextValue(JsonElement el, string forbidden)
    {
        if (el.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in el.EnumerateObject())
            {
                if (prop.Name == "text" && prop.Value.ValueKind == JsonValueKind.String &&
                    string.Equals(prop.Value.GetString(), forbidden, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (ContainsTextValue(prop.Value, forbidden)) return true;
            }
        }
        else if (el.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in el.EnumerateArray())
            {
                if (ContainsTextValue(item, forbidden)) return true;
            }
        }
        return false;
    }

    private static bool IsValidPngDataUri(JsonElement obj, string propName) =>
        obj.TryGetProperty(propName, out var el) &&
        el.ValueKind == JsonValueKind.String &&
        IsValidRawDataUri(el.GetString());

    private static bool IsValidRawDataUri(string? uri)
    {
        const string prefix = "data:image/png;base64,";
        if (string.IsNullOrEmpty(uri) || !uri.StartsWith(prefix, StringComparison.Ordinal))
            return false;
        try
        {
            var bytes = Convert.FromBase64String(uri[prefix.Length..]);
            return bytes.Length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(PngMagic);
        }
        catch
        {
            return false;
        }
    }
}
