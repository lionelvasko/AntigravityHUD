using System.Globalization;
using AntigravityHUD.Shared.Models;

namespace AntigravityHUD.Shared.Formatting;

public static class HudFormatters
{
    public static QuotaTier GetQuotaTier(int? percent)
    {
        if (!percent.HasValue) return QuotaTier.Unknown;
        if (percent.Value >= 50) return QuotaTier.Healthy;
        if (percent.Value >= 20) return QuotaTier.Warning;
        return QuotaTier.Critical;
    }

    public static BurnTier GetBurnTier(double multiplier)
    {
        if (multiplier <= 1.15) return BurnTier.Low;
        if (multiplier <= 2.1) return BurnTier.Moderate;
        return BurnTier.High;
    }

    public static string FormatCountdownShort(QuotaBucket? bucket, DateTimeOffset? nowUtc = null)
    {
        if (bucket is null) return "–";
        if (!bucket.HasActiveReset) return "teljes";
        var rem = bucket.ResetTimeUtc!.Value - (nowUtc ?? DateTimeOffset.UtcNow);
        if (rem.TotalSeconds <= 0) return "hamarosan";
        if (rem.TotalDays >= 1) return $"{(int)rem.TotalDays}n {rem.Hours}ó";
        if (rem.TotalHours >= 1) return $"{(int)rem.TotalHours}ó {rem.Minutes}p";
        return $"{Math.Max(1, (int)rem.TotalMinutes)}p";
    }

    public static string FormatCountdownLong(QuotaBucket? bucket, DateTimeOffset? nowUtc = null)
    {
        if (bucket is null) return "–";
        if (!bucket.HasActiveReset) return "Teljes";
        var rem = bucket.ResetTimeUtc!.Value - (nowUtc ?? DateTimeOffset.UtcNow);
        if (rem.TotalSeconds <= 0) return "Reset hamarosan";
        if (rem.TotalDays >= 1) return $"{(int)rem.TotalDays}n {rem.Hours}ó múlva";
        if (rem.TotalHours >= 1) return $"{(int)rem.TotalHours}ó {rem.Minutes}p múlva";
        return $"{Math.Max(1, (int)rem.TotalMinutes)}p múlva";
    }

    public static string FormatRelativeUpdated(
        DateTimeOffset fetchedAtUtc,
        bool hasData,
        string? errorMessage,
        DateTimeOffset? nowUtc = null)
    {
        if (!string.IsNullOrWhiteSpace(errorMessage))
            return "Figyelem: CLI hiba";
        if (!hasData)
            return "Várakozás az adatokra...";

        var elapsed = (nowUtc ?? DateTimeOffset.UtcNow) - fetchedAtUtc;
        if (elapsed.TotalSeconds < 60)
            return "Frissítve: épp most";
        if (elapsed.TotalHours < 1)
            return $"Frissítve: {(int)elapsed.TotalMinutes} perce";
        return $"Frissítve: {fetchedAtUtc.ToLocalTime():HH:mm}";
    }

    public static string FormatUsd(double pricePer1M)
    {
        if (pricePer1M < 0.1)
            return string.Format(CultureInfo.InvariantCulture, "${0:0.000}", pricePer1M);
        return string.Format(CultureInfo.InvariantCulture, "${0:0.00}", pricePer1M);
    }

    public static string ShortenModelName(string name)
    {
        return name
            .Replace(" (thinking)", "", StringComparison.OrdinalIgnoreCase)
            .Replace("Gemini ", "", StringComparison.OrdinalIgnoreCase)
            .Replace("Claude ", "C. ", StringComparison.OrdinalIgnoreCase)
            .Trim();
    }

    public static bool IsNewerVersion(string? latest, string? current)
    {
        if (string.IsNullOrWhiteSpace(latest) || string.IsNullOrWhiteSpace(current))
            return false;

        if (Version.TryParse(latest.TrimStart('v', 'V'), out var lv) &&
            Version.TryParse(current.TrimStart('v', 'V'), out var cv))
        {
            return lv > cv;
        }
        return false;
    }

    public static bool IsGeminiGroup(QuotaGroup group) =>
        group.Name.Contains("Gemini", StringComparison.OrdinalIgnoreCase);

    public static bool IsThirdPartyGroup(QuotaGroup group) =>
        group.Name.Contains("Claude", StringComparison.OrdinalIgnoreCase) ||
        group.Name.Contains("GPT", StringComparison.OrdinalIgnoreCase) ||
        !IsGeminiGroup(group);

    public static string GetShortGroupName(QuotaGroup group) =>
        IsGeminiGroup(group)
            ? "Gemini"
            : group.Name.Contains("Claude", StringComparison.OrdinalIgnoreCase)
                ? "Claude / 3P"
                : group.Name;

    public static List<QuotaGroup> GetVisibleQuotaGroups(CachedState state, UserSettings settings)
    {
        var result = new List<QuotaGroup>();
        foreach (var g in state.Usage.Groups)
        {
            if (IsGeminiGroup(g) && settings.ShowGeminiQuotas) result.Add(g);
            else if (IsThirdPartyGroup(g) && settings.ShowThirdPartyQuotas) result.Add(g);
        }
        return result;
    }

    public static int? GetLowestVisiblePercent(CachedState state, UserSettings settings)
    {
        int? lowest = null;
        foreach (var g in GetVisibleQuotaGroups(state, settings))
        {
            foreach (var b in g.Buckets)
            {
                if (!lowest.HasValue || b.RemainingPercent < lowest.Value)
                    lowest = b.RemainingPercent;
            }
        }
        return lowest;
    }

    public static (int? LowestPercent, string Tooltip) BuildTraySummary(CachedState state, UserSettings settings)
    {
        int? lowest = null;
        var tipLines = new List<string> { "Antigravity HUD" };

        foreach (var g in GetVisibleQuotaGroups(state, settings))
        {
            var shortName = IsGeminiGroup(g) ? "Gemini" : "Claude";
            var b5h = g.Buckets.FirstOrDefault(b => b.Window == "5h");
            var bW = g.Buckets.FirstOrDefault(b => b.Window == "weekly");

            var parts = new List<string>();
            if (b5h is not null)
            {
                parts.Add($"5ó: {b5h.RemainingPercent}%");
                lowest = !lowest.HasValue ? b5h.RemainingPercent : Math.Min(lowest.Value, b5h.RemainingPercent);
            }
            if (bW is not null)
            {
                parts.Add($"Heti: {bW.RemainingPercent}%");
                lowest = !lowest.HasValue ? bW.RemainingPercent : Math.Min(lowest.Value, bW.RemainingPercent);
            }

            if (parts.Count > 0)
                tipLines.Add($"{shortName} {string.Join(" | ", parts)}");
        }

        if (state.Usage.Groups.Count == 0 && !string.IsNullOrWhiteSpace(state.Usage.ErrorMessage))
        {
            tipLines.Add("CLI hiba – kattints a részletekért");
        }

        return (lowest, string.Join("\n", tipLines));
    }
}
