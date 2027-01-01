using AntigravityHUD.Shared.Models;

namespace AntigravityHUD.Shared.Models;

public enum QuotaTier
{
    Unknown,
    Healthy,
    Warning,
    Critical
}

public enum BurnTier
{
    Low,
    Moderate,
    High
}

public sealed record QuotaGaugeItem(
    string GroupKey,
    string GroupTitle,
    string Window,
    string WindowLabel,
    int Percent,
    double Fraction,
    string CountdownShort,
    string CountdownLong,
    string ResetLocalText,
    bool HasActiveReset,
    QuotaTier Tier,
    bool IsBlockedByWeeklyCap = false);

public sealed record TrendDataPoint(
    DateTimeOffset TimestampUtc,
    int Percent);

public sealed record TrendSeries(
    string Key,
    string Label,
    bool IsPrimary,
    IReadOnlyList<TrendDataPoint> Points);

public sealed record ModelCostBarItem(
    string Name,
    string ShortName,
    string Provider,
    bool IsUnlocked,
    double InputPer1M,
    double OutputPer1M,
    double? CachePer1M,
    double BlendedPer1M,
    double SelectedMetricPer1M,
    double NormalizedRatio,
    double Multiplier,
    BurnTier BurnTier,
    string ThroughputLabel,
    string TypicalTaskEstimateHu,
    string CliSampleId,
    string DocsUrl);

public sealed record EffortVisualItem(
    EffortGuideItem Guide,
    int SpeedScore,
    int DepthScore,
    int QuotaCostScore);
