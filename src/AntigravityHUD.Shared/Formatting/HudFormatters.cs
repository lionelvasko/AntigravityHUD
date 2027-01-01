using System.Globalization;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;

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

    public static string FormatCountdownShort(QuotaBucket? bucket, DateTimeOffset? nowUtc = null, string lang = "en") =>
        LocalizationService.FormatCountdownShort(bucket, lang, nowUtc);

    public static string FormatCountdownLong(QuotaBucket? bucket, DateTimeOffset? nowUtc = null, string lang = "en") =>
        LocalizationService.FormatCountdownLong(bucket, lang, nowUtc);

    public static string FormatRelativeUpdated(
        DateTimeOffset fetchedAtUtc,
        bool hasData,
        string? errorMessage,
        DateTimeOffset? nowUtc = null,
        string lang = "en")
    {
        var l = LocalizationService.NormalizeLanguage(lang);
        if (!string.IsNullOrWhiteSpace(errorMessage))
            return LocalizationService.T(l, "updated.cli_error");
        if (!hasData)
            return LocalizationService.T(l, "updated.waiting");

        var elapsed = (nowUtc ?? DateTimeOffset.UtcNow) - fetchedAtUtc;
        if (elapsed.TotalSeconds < 60)
            return LocalizationService.T(l, "updated.just_now");
        if (elapsed.TotalHours < 1)
            return LocalizationService.Tf(l, "updated.mins_ago", Math.Max(1, (int)elapsed.TotalMinutes));
        return LocalizationService.Tf(l, "updated.at_time", fetchedAtUtc.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture));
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

        if (!TryParseSemVer(latest, out var latestCore, out var latestPre) ||
            !TryParseSemVer(current, out var currentCore, out var currentPre))
        {
            return false;
        }

        if (latestCore != currentCore)
            return latestCore > currentCore;

        bool latestIsPre = !string.IsNullOrEmpty(latestPre);
        bool currentIsPre = !string.IsNullOrEmpty(currentPre);
        if (!latestIsPre && currentIsPre) return true;
        if (latestIsPre && !currentIsPre) return false;
        if (!latestIsPre) return false;

        return StringComparer.OrdinalIgnoreCase.Compare(latestPre, currentPre) > 0;
    }

    private static bool TryParseSemVer(string raw, out Version core, out string preRelease)
    {
        core = new Version(0, 0, 0);
        preRelease = "";

        var trimmed = raw.Trim().TrimStart('v', 'V');
        if (string.IsNullOrWhiteSpace(trimmed)) return false;

        var plusIdx = trimmed.IndexOf('+');
        if (plusIdx >= 0) trimmed = trimmed[..plusIdx];

        var dashIdx = trimmed.IndexOf('-');
        string corePart = dashIdx >= 0 ? trimmed[..dashIdx] : trimmed;
        preRelease = dashIdx >= 0 ? trimmed[(dashIdx + 1)..].Trim() : "";

        if (!Version.TryParse(corePart, out var parsed) || parsed is null)
            return false;

        core = new Version(
            parsed.Major,
            Math.Max(0, parsed.Minor),
            Math.Max(0, parsed.Build));
        return true;
    }

    public static bool TryValidateExternalHttpsUrl(string? rawUrl, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(rawUrl)) return false;
        if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out var parsed)) return false;
        if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return false;
        if (string.IsNullOrWhiteSpace(parsed.Host)) return false;
        uri = parsed;
        return true;
    }

    public static bool IsGroupBlockedByWeeklyCap(QuotaGroup group) =>
        group.Buckets.Any(b =>
            string.Equals(b.Window, "weekly", StringComparison.OrdinalIgnoreCase) &&
            b.RemainingPercent <= 0);

    public static bool IsBucketBlockedByWeeklyCap(QuotaGroup group, QuotaBucket bucket) =>
        string.Equals(bucket.Window, "5h", StringComparison.OrdinalIgnoreCase) &&
        IsGroupBlockedByWeeklyCap(group);

    public static int GetEffectiveRemainingPercent(QuotaGroup group, QuotaBucket bucket) =>
        IsBucketBlockedByWeeklyCap(group, bucket) ? 0 : bucket.RemainingPercent;

    public static double GetEffectiveRemainingFraction(QuotaGroup group, QuotaBucket bucket) =>
        IsBucketBlockedByWeeklyCap(group, bucket) ? 0.0 : Math.Clamp(bucket.RemainingFraction, 0.0, 1.0);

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
                int pct = GetEffectiveRemainingPercent(g, b);
                if (!lowest.HasValue || pct < lowest.Value)
                    lowest = pct;
            }
        }
        return lowest;
    }

    public static TrayMetricResult BuildTraySummaryDetailed(CachedState state, UserSettings settings) =>
        TrayMetricResolver.Resolve(state.Usage, settings);

    public static (int? LowestPercent, string Tooltip) BuildTraySummary(CachedState state, UserSettings settings)
    {
        var res = TrayMetricResolver.Resolve(state.Usage, settings);
        return (res.Percent, res.Tooltip);
    }
}
