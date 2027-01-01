using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using Xunit;

namespace AntigravityHUD.Shared.Tests;

public sealed class HudFormattersAndChartsTests
{
    [Fact]
    public void QuotaAndBurnTiers_RespectThresholds()
    {
        Assert.Equal(QuotaTier.Unknown, HudFormatters.GetQuotaTier(null));
        Assert.Equal(QuotaTier.Healthy, HudFormatters.GetQuotaTier(50));
        Assert.Equal(QuotaTier.Warning, HudFormatters.GetQuotaTier(49));
        Assert.Equal(QuotaTier.Warning, HudFormatters.GetQuotaTier(20));
        Assert.Equal(QuotaTier.Critical, HudFormatters.GetQuotaTier(19));

        Assert.Equal(BurnTier.Low, HudFormatters.GetBurnTier(1.0));
        Assert.Equal(BurnTier.Low, HudFormatters.GetBurnTier(1.15));
        Assert.Equal(BurnTier.Moderate, HudFormatters.GetBurnTier(1.5));
        Assert.Equal(BurnTier.High, HudFormatters.GetBurnTier(2.5));
    }

    [Fact]
    public void FormatCountdownShort_HandlesAllRanges()
    {
        var now = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal("–", HudFormatters.FormatCountdownShort(null, now));
        Assert.Equal("full", HudFormatters.FormatCountdownShort(new QuotaBucket(), now));
        Assert.Equal("soon", HudFormatters.FormatCountdownShort(new QuotaBucket { ResetTimeUtc = now.AddSeconds(-5) }, now));
        Assert.Equal("2d 3h", HudFormatters.FormatCountdownShort(new QuotaBucket { ResetTimeUtc = now.AddDays(2).AddHours(3) }, now));
        Assert.Equal("4h 15m", HudFormatters.FormatCountdownShort(new QuotaBucket { ResetTimeUtc = now.AddHours(4).AddMinutes(15) }, now));
        Assert.Equal("12m", HudFormatters.FormatCountdownShort(new QuotaBucket { ResetTimeUtc = now.AddMinutes(12) }, now));
    }

    [Fact]
    public void FormatUsd_UsesThreeDecimalsBelowTenCents()
    {
        Assert.Equal("$0.075", HudFormatters.FormatUsd(0.075));
        Assert.Equal("$1.50", HudFormatters.FormatUsd(1.5));
        Assert.Equal("$15.00", HudFormatters.FormatUsd(15.0));
    }

    [Fact]
    public void BuildQuotaGauges_RespectsVisibilityFilters()
    {
        var state = CreateSampleState();
        var settings = new UserSettings { ShowGeminiQuotas = true, ShowThirdPartyQuotas = false };

        var gauges = ChartDataBuilder.BuildQuotaGauges(state, settings);
        Assert.Equal(2, gauges.Count);
        Assert.All(gauges, g => Assert.Equal("gemini", g.GroupKey));
    }

    [Fact]
    public void BuildTrendSeries_HandlesZeroOneAndManyPoints()
    {
        var now = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var emptyState = new CachedState();
        Assert.Empty(ChartDataBuilder.BuildTrendSeries(new QuotaHistoryStore(), emptyState, TimeSpan.FromHours(24), now));

        var liveState = CreateSampleState(now);
        var single = ChartDataBuilder.BuildTrendSeries(new QuotaHistoryStore(), liveState, TimeSpan.FromHours(24), now);
        Assert.NotEmpty(single);
        Assert.All(single, s => Assert.Single(s.Points));

        var hist = new QuotaHistoryStore
        {
            Points =
            [
                new() { TimestampUtc = now.AddHours(-48), Gemini5hPercent = 20 }, // outside 24h
                new() { TimestampUtc = now.AddHours(-3), Gemini5hPercent = 95, Claude5hPercent = 100 },
                new() { TimestampUtc = now.AddHours(-1), Gemini5hPercent = 88, Claude5hPercent = 90 }
            ]
        };
        var many = ChartDataBuilder.BuildTrendSeries(hist, liveState, TimeSpan.FromHours(24), now);
        var g5 = many.First(s => s.Key == "gemini5h");
        Assert.Equal(3, g5.Points.Count);
        Assert.Equal(95, g5.Points[0].Percent);
        Assert.Equal(81, g5.Points[^1].Percent);
    }

    [Fact]
    public void BuildModelCostBars_SortsAndNormalizesSafely()
    {
        var state = CreateSampleState();
        var settings = new UserSettings { HideUnavailableModels = true };

        var byBlended = ChartDataBuilder.BuildModelCostBars(state, settings, "Blended");
        Assert.Equal(2, byBlended.Count);
        Assert.Equal("Helium", byBlended[0].ShortName);
        Assert.Equal(1.0, byBlended[1].NormalizedRatio);

        // Zero-safe normalization
        state.Catalog.Clear();
        state.Catalog.Add(new ModelCatalogItem
        {
            Name = "FreeModel",
            IsUnlockedOnAccount = true,
            InputPricePer1M = 0,
            OutputPricePer1M = 0,
            BlendedPricePer1M = 0
        });
        var zeroBars = ChartDataBuilder.BuildModelCostBars(state, settings, "Blended");
        Assert.Single(zeroBars);
        Assert.False(double.IsNaN(zeroBars[0].NormalizedRatio));
    }

    [Fact]
    public void BuildEffortVisualItems_HasFiveOrderedTiersWithValidScores()
    {
        var items = ChartDataBuilder.BuildEffortVisualItems();
        Assert.Equal(5, items.Count);
        Assert.Equal(5, items[0].SpeedScore);
        Assert.Equal(1, items[0].QuotaCostScore);
        Assert.Equal(1, items[^1].SpeedScore);
        Assert.Equal(5, items[^1].QuotaCostScore);
    }

    [Theory]
    [InlineData("en", "Weekly cap reached")]
    [InlineData("hu", "Heti limit elérve")]
    [InlineData("de", "Wochenlimit erreicht")]
    public void BuildQuotaGauges_Blocks5hWhenWeeklyIsZero(string lang, string expectedLabel)
    {
        var state = new CachedState
        {
            Usage = new UsageSnapshot
            {
                Groups =
                [
                    new QuotaGroup
                    {
                        Name = "Claude / 3P",
                        Buckets =
                        [
                            new QuotaBucket { Window = "5h", RemainingFraction = 1.0 },
                            new QuotaBucket { Window = "weekly", RemainingFraction = 0.0, ResetTimeUtc = DateTimeOffset.UtcNow.AddDays(2) }
                        ]
                    }
                ]
            }
        };

        var gauges = ChartDataBuilder.BuildQuotaGauges(state, new UserSettings(), lang: lang);
        var g5h = gauges.First(g => g.Window == "5h");
        Assert.Equal(0, g5h.Percent);
        Assert.Equal(0.0, g5h.Fraction);
        Assert.Equal(QuotaTier.Critical, g5h.Tier);
        Assert.True(g5h.IsBlockedByWeeklyCap);
        Assert.Equal(expectedLabel, g5h.CountdownShort);
        Assert.False(g5h.HasActiveReset);

        var (_, _, c5, cw) = ChartDataBuilder.ExtractSnapshotPercents(state.Usage);
        Assert.Equal(0, c5);
        Assert.Equal(0, cw);
    }

    [Fact]
    public void BuildQuotaGauges_DoesNotClamp5hWhenWeeklyIsPositive()
    {
        var state = new CachedState
        {
            Usage = new UsageSnapshot
            {
                Groups =
                [
                    new QuotaGroup
                    {
                        Name = "Gemini Models",
                        Buckets =
                        [
                            new QuotaBucket { Window = "5h", RemainingFraction = 0.80 },
                            new QuotaBucket { Window = "weekly", RemainingFraction = 0.60 }
                        ]
                    }
                ]
            }
        };

        var gauges = ChartDataBuilder.BuildQuotaGauges(state, new UserSettings(), lang: "en");
        var g5h = gauges.First(g => g.Window == "5h");
        Assert.Equal(80, g5h.Percent);
        Assert.False(g5h.IsBlockedByWeeklyCap);
        Assert.Equal(QuotaTier.Healthy, g5h.Tier);
    }

    [Theory]
    [InlineData("1.3.0-beta.1", "1.2.0", true)]
    [InlineData("1.2.0", "1.2.0-beta.1", true)]
    [InlineData("1.2.0-beta.1", "1.2.0", false)]
    [InlineData("1.2.0-beta.2", "1.2.0-beta.1", true)]
    [InlineData("v1.2.0", "1.2.0", false)]
    [InlineData("1.2.1", "1.2.0", true)]
    public void IsNewerVersion_SupportsSemVerPreRelease(string latest, string current, bool expected)
    {
        Assert.Equal(expected, HudFormatters.IsNewerVersion(latest, current));
    }

    [Theory]
    [InlineData("https://antigravity.google/docs/models", true)]
    [InlineData("https://github.com/lionelvasko/AntigravityHUD", true)]
    [InlineData("http://antigravity.google/docs/models", false)]
    [InlineData("file:///C:/Windows/System32/cmd.exe", false)]
    [InlineData("ms-msdt:/id PCWDiagnostic", false)]
    [InlineData(@"C:\temp\evil.exe", false)]
    [InlineData("", false)]
    public void TryValidateExternalHttpsUrl_AllowsOnlyHttps(string rawUrl, bool expected)
    {
        Assert.Equal(expected, HudFormatters.TryValidateExternalHttpsUrl(rawUrl, out var uri));
        if (expected) Assert.NotNull(uri);
    }

    private static CachedState CreateSampleState(DateTimeOffset? fetched = null) => new()
    {
        Usage = new UsageSnapshot
        {
            FetchedAtUtc = fetched ?? DateTimeOffset.UtcNow,
            Groups =
            [
                new QuotaGroup
                {
                    Name = "Gemini Models",
                    Buckets =
                    [
                        new QuotaBucket { Window = "5h", RemainingFraction = 0.81 },
                        new QuotaBucket { Window = "weekly", RemainingFraction = 0.65 }
                    ]
                },
                new QuotaGroup
                {
                    Name = "Claude / 3P",
                    Buckets =
                    [
                        new QuotaBucket { Window = "5h", RemainingFraction = 1.0 },
                        new QuotaBucket { Window = "weekly", RemainingFraction = 0.9 }
                    ]
                }
            ]
        },
        Catalog =
        [
            new ModelCatalogItem
            {
                Name = "Gemini Helium",
                IsUnlockedOnAccount = true,
                InputPricePer1M = 1.5,
                OutputPricePer1M = 7.5,
                BlendedPricePer1M = 3.0,
                RelativeQuotaMultiplier = 1.0
            },
            new ModelCatalogItem
            {
                Name = "Gemini Neon",
                IsUnlockedOnAccount = true,
                InputPricePer1M = 3.0,
                OutputPricePer1M = 15.0,
                BlendedPricePer1M = 6.0,
                RelativeQuotaMultiplier = 2.0
            },
            new ModelCatalogItem
            {
                Name = "Locked Model",
                IsUnlockedOnAccount = false,
                InputPricePer1M = 10.0,
                OutputPricePer1M = 50.0,
                BlendedPricePer1M = 20.0,
                RelativeQuotaMultiplier = 6.0
            }
        ]
    };
}
