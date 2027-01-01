using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;

namespace AntigravityHUD.Shared.Analytics;

public static class ChartDataBuilder
{
    public static List<QuotaGaugeItem> BuildQuotaGauges(
        CachedState state,
        UserSettings settings,
        DateTimeOffset? nowUtc = null,
        string lang = "en")
    {
        var l = LocalizationService.NormalizeLanguage(lang);
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        var gauges = new List<QuotaGaugeItem>();

        foreach (var group in HudFormatters.GetVisibleQuotaGroups(state, settings))
        {
            var isGemini = HudFormatters.IsGeminiGroup(group);
            var groupKey = isGemini ? "gemini" : "claude";
            var groupTitle = isGemini ? "Gemini" : "Claude";

            foreach (var b in group.Buckets.OrderBy(x => x.Window == "5h" ? 0 : 1))
            {
                bool blockedByWeekly = HudFormatters.IsBucketBlockedByWeeklyCap(group, b);
                int effectivePct = HudFormatters.GetEffectiveRemainingPercent(group, b);
                double effectiveFrac = HudFormatters.GetEffectiveRemainingFraction(group, b);

                var windowLabel = b.Window == "5h"
                    ? LocalizationService.T(l, "quota.5h_short")
                    : LocalizationService.T(l, "quota.weekly_short");
                var resetText = blockedByWeekly
                    ? LocalizationService.T(l, "quota.weekly_cap_reached")
                    : b.HasActiveReset
                        ? LocalizationService.Tf(l, "quota.reset_prefix", b.ResetTimeUtc!.Value.ToLocalTime().ToString("MM.dd. HH:mm"))
                        : LocalizationService.T(l, "quota.full_label");

                gauges.Add(new QuotaGaugeItem(
                    GroupKey: groupKey,
                    GroupTitle: groupTitle,
                    Window: b.Window,
                    WindowLabel: windowLabel,
                    Percent: effectivePct,
                    Fraction: effectiveFrac,
                    CountdownShort: blockedByWeekly
                        ? LocalizationService.T(l, "quota.weekly_cap_reached")
                        : HudFormatters.FormatCountdownShort(b, now, l),
                    CountdownLong: blockedByWeekly
                        ? LocalizationService.T(l, "quota.blocked_by_weekly_detail")
                        : HudFormatters.FormatCountdownLong(b, now, l),
                    ResetLocalText: resetText,
                    HasActiveReset: !blockedByWeekly && b.HasActiveReset,
                    Tier: blockedByWeekly ? QuotaTier.Critical : HudFormatters.GetQuotaTier(effectivePct),
                    IsBlockedByWeeklyCap: blockedByWeekly));
            }
        }

        return gauges;
    }

    public static IReadOnlyList<TrendSeries> BuildTrendSeries(
        QuotaHistoryStore history,
        CachedState currentState,
        TimeSpan window,
        DateTimeOffset? nowUtc = null,
        string lang = "en")
    {
        var l = LocalizationService.NormalizeLanguage(lang);
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        var cutoff = now - window;

        var filtered = history.Points
            .Where(p => p.TimestampUtc >= cutoff)
            .OrderBy(p => p.TimestampUtc)
            .ToList();

        // Append live current snapshot if it carries usage data
        var (g5, gw, c5, cw) = ExtractSnapshotPercents(currentState.Usage);
        if (g5.HasValue || gw.HasValue || c5.HasValue || cw.HasValue)
        {
            var liveTime = currentState.Usage.FetchedAtUtc >= cutoff
                ? currentState.Usage.FetchedAtUtc
                : now;
            var last = filtered.LastOrDefault();
            if (last is null ||
                (liveTime - last.TimestampUtc).TotalSeconds > 30 ||
                last.Gemini5hPercent != g5 ||
                last.GeminiWeeklyPercent != gw ||
                last.Claude5hPercent != c5 ||
                last.ClaudeWeeklyPercent != cw)
            {
                filtered.Add(new QuotaHistoryPoint
                {
                    TimestampUtc = liveTime,
                    Gemini5hPercent = g5,
                    GeminiWeeklyPercent = gw,
                    Claude5hPercent = c5,
                    ClaudeWeeklyPercent = cw,
                    RemainingCredits = currentState.Usage.RemainingCredits
                });
            }
        }

        var series = new List<TrendSeries>();
        AddSeries(series, "gemini5h", LocalizationService.T(l, "chart.series_gemini_5h"), true, filtered, p => p.Gemini5hPercent);
        AddSeries(series, "geminiWeekly", LocalizationService.T(l, "chart.series_gemini_weekly"), true, filtered, p => p.GeminiWeeklyPercent);
        AddSeries(series, "claude5h", LocalizationService.T(l, "chart.series_claude_5h"), false, filtered, p => p.Claude5hPercent);
        AddSeries(series, "claudeWeekly", LocalizationService.T(l, "chart.series_claude_weekly"), false, filtered, p => p.ClaudeWeeklyPercent);
        return series;
    }

    private static void AddSeries(
        List<TrendSeries> target,
        string key,
        string label,
        bool isPrimary,
        List<QuotaHistoryPoint> source,
        Func<QuotaHistoryPoint, int?> selector)
    {
        var pts = source
            .Select(p => (p.TimestampUtc, Val: selector(p)))
            .Where(x => x.Val.HasValue)
            .Select(x => new TrendDataPoint(x.TimestampUtc, Math.Clamp(x.Val!.Value, 0, 100)))
            .ToList();

        if (pts.Count > 0)
            target.Add(new TrendSeries(key, label, isPrimary, pts));
    }

    public static (int? Gemini5h, int? GeminiWeekly, int? Claude5h, int? ClaudeWeekly) ExtractSnapshotPercents(UsageSnapshot usage)
    {
        var gemGroup = usage.Groups.FirstOrDefault(HudFormatters.IsGeminiGroup);
        var claudeGroup = usage.Groups.FirstOrDefault(g => !HudFormatters.IsGeminiGroup(g));

        var g5 = gemGroup?.Buckets.FirstOrDefault(b => b.Window == "5h");
        var gw = gemGroup?.Buckets.FirstOrDefault(b => b.Window == "weekly");
        var c5 = claudeGroup?.Buckets.FirstOrDefault(b => b.Window == "5h");
        var cw = claudeGroup?.Buckets.FirstOrDefault(b => b.Window == "weekly");

        return (
            gemGroup is not null && g5 is not null ? HudFormatters.GetEffectiveRemainingPercent(gemGroup, g5) : null,
            gemGroup is not null && gw is not null ? HudFormatters.GetEffectiveRemainingPercent(gemGroup, gw) : null,
            claudeGroup is not null && c5 is not null ? HudFormatters.GetEffectiveRemainingPercent(claudeGroup, c5) : null,
            claudeGroup is not null && cw is not null ? HudFormatters.GetEffectiveRemainingPercent(claudeGroup, cw) : null
        );
    }

    public static IReadOnlyList<ModelCostBarItem> BuildModelCostBars(
        CachedState state,
        UserSettings settings,
        string sortBy = "Blended",
        string lang = "en")
    {
        var l = LocalizationService.NormalizeLanguage(lang);
        var candidates = state.Catalog
            .Where(m => m.InputPricePer1M.HasValue && m.OutputPricePer1M.HasValue && m.BlendedPricePer1M.HasValue)
            .Where(m => !settings.HideUnavailableModels || m.IsUnlockedOnAccount)
            .ToList();

        if (candidates.Count == 0) return [];

        Func<ModelCatalogItem, double> selector = sortBy switch
        {
            "Output" => m => m.OutputPricePer1M!.Value,
            "Input" => m => m.InputPricePer1M!.Value,
            _ => m => m.BlendedPricePer1M!.Value
        };

        var sorted = candidates.OrderBy(selector).ThenBy(m => m.Name).ToList();
        double maxMetric = sorted.Max(selector);
        if (maxMetric <= 0) maxMetric = 1.0;

        return sorted.Select(m =>
        {
            double selectedVal = selector(m);
            double ratio = maxMetric > 0 ? Math.Clamp(selectedVal / maxMetric, 0.04, 1.0) : 0.04;
            double mult = m.RelativeQuotaMultiplier ?? 1.0;

            return new ModelCostBarItem(
                Name: m.Name,
                ShortName: HudFormatters.ShortenModelName(m.Name),
                Provider: m.Provider,
                IsUnlocked: m.IsUnlockedOnAccount,
                InputPer1M: m.InputPricePer1M!.Value,
                OutputPer1M: m.OutputPricePer1M!.Value,
                CachePer1M: m.CacheReadPricePer1M,
                BlendedPer1M: m.BlendedPricePer1M!.Value,
                SelectedMetricPer1M: selectedVal,
                NormalizedRatio: ratio,
                Multiplier: mult,
                BurnTier: HudFormatters.GetBurnTier(mult),
                ThroughputLabel: m.ThroughputLabel,
                TypicalTaskEstimateHu: LocalizationService.FormatTypicalTaskEstimate(m, l),
                CliSampleId: m.CliSampleId,
                DocsUrl: m.DocsUrl);
        }).ToList();
    }

    public static IReadOnlyList<EffortVisualItem> BuildEffortVisualItems(string lang = "en")
    {
        var guide = LocalizationService.BuildEffortGuide(lang);
        var items = new List<EffortVisualItem>(guide.Count);

        foreach (var g in guide)
        {
            var (speed, depth, cost) = g.QuotaTier switch
            {
                "low" => (5, 2, 1),
                "med" when g.RecommendedModel.Contains("Orchestrator", StringComparison.OrdinalIgnoreCase) => (4, 4, 2),
                "med" => (3, 4, 3),
                "high" => (2, 5, 4),
                _ => (1, 5, 5)
            };
            items.Add(new EffortVisualItem(g, speed, depth, cost));
        }

        return items;
    }
}
