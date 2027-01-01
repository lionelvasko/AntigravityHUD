using AntigravityHUD.Shared.Models;

namespace AntigravityHUD.Shared.Services;

public sealed record TrayMetricResult(
    int? Percent,
    string SourceMode,
    string WindowMode,
    string Tooltip);

public static class TrayMetricResolver
{
    public static TrayMetricResult Resolve(UsageSnapshot usage, UserSettings settings)
    {
        var lang = LocalizationService.NormalizeLanguage(settings.Language);
        var source = LocalizationService.NormalizeTraySource(settings.TrayMetricSource);
        var window = LocalizationService.NormalizeTrayWindow(settings.TrayMetricWindow);

        var targetGroups = SelectTargetGroups(usage.Groups, settings, source);
        int? percent = ComputePercent(targetGroups, window);

        var activeBadge = BuildActiveBadge(lang, source, window);
        var tipLines = new List<string> { $"Antigravity HUD · {activeBadge}" };

        foreach (var g in usage.Groups)
        {
            bool isGemini = IsGeminiGroup(g);
            bool isExplicitTarget = (source == LocalizationService.SourceGemini && isGemini) ||
                                    (source == LocalizationService.SourceClaude && !isGemini);
            bool isVisible = (isGemini && settings.ShowGeminiQuotas) || (!isGemini && settings.ShowThirdPartyQuotas);

            if (!isVisible && !isExplicitTarget) continue;

            var shortName = isGemini ? "Gemini" : "Claude";
            var b5h = g.Buckets.FirstOrDefault(b => b.Window == "5h");
            var bW = g.Buckets.FirstOrDefault(b => b.Window == "weekly");

            var parts = new List<string>();
            if (b5h is not null)
                parts.Add($"{LocalizationService.T(lang, "tray.win_5h")}: {AntigravityHUD.Shared.Formatting.HudFormatters.GetEffectiveRemainingPercent(g, b5h)}%");
            if (bW is not null)
                parts.Add($"{LocalizationService.T(lang, "tray.win_weekly")}: {AntigravityHUD.Shared.Formatting.HudFormatters.GetEffectiveRemainingPercent(g, bW)}%");

            if (parts.Count > 0)
                tipLines.Add($"{shortName} {string.Join(" | ", parts)}");
        }

        if (usage.Groups.Count == 0 && !string.IsNullOrWhiteSpace(usage.ErrorMessage))
        {
            tipLines.Add(LocalizationService.T(lang, "tray.cli_error"));
        }

        var tooltip = string.Join("\n", tipLines);
        if (tooltip.Length > 126) tooltip = tooltip[..123] + "...";

        return new TrayMetricResult(percent, source, window, tooltip);
    }

    private static bool IsGeminiGroup(QuotaGroup g) =>
        g.Name.Contains("Gemini", StringComparison.OrdinalIgnoreCase);

    private static List<QuotaGroup> SelectTargetGroups(
        List<QuotaGroup> allGroups,
        UserSettings settings,
        string source)
    {
        if (source == LocalizationService.SourceGemini)
            return allGroups.Where(IsGeminiGroup).ToList();

        if (source == LocalizationService.SourceClaude)
            return allGroups.Where(g => !IsGeminiGroup(g)).ToList();

        // Auto: respect visible group toggles, fallback to all if both are hidden
        var visible = allGroups
            .Where(g => IsGeminiGroup(g) ? settings.ShowGeminiQuotas : settings.ShowThirdPartyQuotas)
            .ToList();
        return visible.Count > 0 ? visible : allGroups;
    }

    private static int? ComputePercent(List<QuotaGroup> groups, string window)
    {
        int? lowest = null;
        foreach (var g in groups)
        {
            IEnumerable<QuotaBucket> candidates = window switch
            {
                LocalizationService.Window5h => g.Buckets.Where(b => b.Window == "5h"),
                LocalizationService.WindowWeekly => g.Buckets.Where(b => b.Window == "weekly"),
                _ => g.Buckets
            };

            foreach (var b in candidates)
            {
                int pct = AntigravityHUD.Shared.Formatting.HudFormatters.GetEffectiveRemainingPercent(g, b);
                if (!lowest.HasValue || pct < lowest.Value)
                    lowest = pct;
            }
        }
        return lowest;
    }

    private static string BuildActiveBadge(string lang, string source, string window)
    {
        string srcLabel = source switch
        {
            LocalizationService.SourceGemini => "Gemini",
            LocalizationService.SourceClaude => "Claude",
            _ => "Auto"
        };

        if (window == LocalizationService.Window5h)
            return $"{srcLabel} {LocalizationService.T(lang, "tray.win_5h")}";
        if (window == LocalizationService.WindowWeekly)
            return $"{srcLabel} {LocalizationService.T(lang, "tray.win_weekly")}";

        return srcLabel;
    }
}
