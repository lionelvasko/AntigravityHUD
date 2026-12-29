namespace AntigravityHUD.Shared.Models;

public sealed class UserSettings
{
    public bool ShowGeminiQuotas { get; set; } = true;
    public bool ShowThirdPartyQuotas { get; set; } = true;
    public bool ShowAiCredits { get; set; } = true;
    public bool ShowReleaseBanner { get; set; } = true;
    public bool ShowModelsTab { get; set; } = true;
    public bool ShowEffortTab { get; set; } = true;
    public bool ShowPricingTab { get; set; } = true;
    public bool ShowTokenPricesOnModelCards { get; set; } = true;
    public string PricingSubTab { get; set; } = "Models";    // "Models" | "Plans"
    public string PricingSortBy { get; set; } = "Blended";   // "Blended" | "Output" | "Input"
    public bool HideUnavailableModels { get; set; } = true;
    public bool CompactMode { get; set; } = false;
    public string ThemePreference { get; set; } = "System"; // "System" | "Dark" | "Light"
    public int RefreshIntervalMinutes { get; set; } = 5;     // 0 | 2 | 5 | 15
    public bool EnableGlobalHotkey { get; set; } = true;     // Win+Alt+A
    public bool ShowRamInFooter { get; set; } = true;
    public string ActiveTab { get; set; } = "Quotas";        // "Quotas" | "Models" | "Effort" | "Pricing"
    public string Language { get; set; } = "en";             // "en" | "hu" | "de"
    public string TrayMetricSource { get; set; } = "Auto";   // "Auto" | "Gemini" | "Claude"
    public string TrayMetricWindow { get; set; } = "Min";    // "Min" | "5h" | "weekly"
    public bool AutoCheckUpdatesOnStartup { get; set; } = true;
    public bool AutoInstallUpdates { get; set; } = false;
    public string UpdateFeedUrl { get; set; } = "https://api.github.com/repos/lionelvasko/AntigravityHUD/releases/latest";
}

public sealed class QuotaBucket
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Window { get; set; } = ""; // "5h" | "weekly"
    public double RemainingFraction { get; set; } = 1.0;
    public DateTimeOffset? ResetTimeUtc { get; set; }
    public string Description { get; set; } = "";

    public int RemainingPercent => (int)Math.Clamp(Math.Round(RemainingFraction * 100.0), 0, 100);
    public bool HasActiveReset => ResetTimeUtc.HasValue && ResetTimeUtc.Value.Year > 2000;
}

public sealed class QuotaGroup
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public List<QuotaBucket> Buckets { get; set; } = [];
}

public sealed class AgyModelEntry
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
}

public sealed class UsageSnapshot
{
    public DateTimeOffset FetchedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<QuotaGroup> Groups { get; set; } = [];
    public double? RemainingCredits { get; set; }
    public string CreditsUpgradeUri { get; set; } = "https://antigravity.google/g1-upgrade";
    public string InstalledCliVersion { get; set; } = "";
    public List<string> AvailableModelIds { get; set; } = [];
    public List<AgyModelEntry> AvailableModels { get; set; } = [];
    public string? ErrorMessage { get; set; }
}

public sealed class ModelCatalogItem
{
    public string Name { get; set; } = "";
    public string Provider { get; set; } = "Google";
    public bool IsUnlockedOnAccount { get; set; }
    public List<string> AvailableEfforts { get; set; } = [];
    public string DefaultEffort { get; set; } = "";
    public string ContextWindow { get; set; } = "";
    public string SpeedLabel { get; set; } = "";
    public string RoleLabel { get; set; } = "";
    public string SummaryHu { get; set; } = "";
    public string WhenToUseHu { get; set; } = "";
    public string RecommendedEffortHu { get; set; } = "";
    public string PlanAvailability { get; set; } = "";
    public string DocsUrl { get; set; } = "https://antigravity.google/docs/models";
    public bool IsNewLaunch { get; set; }
    public string CliSampleId { get; set; } = "";
    public string LaunchDate { get; set; } = "";
    public double? InputPricePer1M { get; set; }
    public double? OutputPricePer1M { get; set; }
    public double? CacheReadPricePer1M { get; set; }
    public double? BlendedPricePer1M { get; set; }
    public double? RelativeQuotaMultiplier { get; set; }
    public string ThroughputLabel { get; set; } = "";
    public string TypicalTaskEstimateHu { get; set; } = "";
    public bool IsLivePriced { get; set; }
}

public sealed class EffortGuideItem
{
    public string TaskTitleHu { get; set; } = "";
    public string ExamplesHu { get; set; } = "";
    public string RecommendedModel { get; set; } = "";
    public string EffortLevel { get; set; } = "";
    public string QuotaImpactHu { get; set; } = "";
    public string QuotaTier { get; set; } = "low"; // "low" | "med" | "high" | "max"
    public string CliCommand { get; set; } = "";
    public string TipHu { get; set; } = "";
}

public sealed class PlanInfo
{
    public string Name { get; set; } = "";
    public string PriceUsd { get; set; } = "";
    public string QuotaCycleHu { get; set; } = "";
    public List<string> HighlightsHu { get; set; } = [];
    public bool IsPersonal { get; set; } = true;
    public bool IsHighlighted { get; set; }
}

public sealed class ReleaseInfo
{
    public string LatestModelVersion { get; set; } = "";
    public string LatestModelDate { get; set; } = "";
    public string LatestModelSummary { get; set; } = "";
    public string LatestModelUrl { get; set; } = "https://antigravity.google/docs/changelog";
    public string LatestHubVersion { get; set; } = "";
    public string LatestCliVersion { get; set; } = "";
    public string ContentHash { get; set; } = "";
}

public sealed class CachedState
{
    public UsageSnapshot Usage { get; set; } = new();
    public List<ModelCatalogItem> Catalog { get; set; } = [];
    public List<PlanInfo> Plans { get; set; } = [];
    public ReleaseInfo Releases { get; set; } = new();
    public Dictionary<string, string> DocsETags { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTimeOffset? DocsFetchedAtUtc { get; set; }
    public DateTimeOffset? PricingFetchedAtUtc { get; set; }
}

public sealed class QuotaHistoryPoint
{
    public DateTimeOffset TimestampUtc { get; set; }
    public int? Gemini5hPercent { get; set; }
    public int? GeminiWeeklyPercent { get; set; }
    public int? Claude5hPercent { get; set; }
    public int? ClaudeWeeklyPercent { get; set; }
    public double? RemainingCredits { get; set; }
}

public sealed class QuotaHistoryStore
{
    public List<QuotaHistoryPoint> Points { get; set; } = [];
}
