using System.Text.Json;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Native;
using AntigravityHUD.Shared.Services;
using Xunit;

namespace AntigravityHUD.Shared.Tests;

public sealed class LocalizationAndTrayMetricTests
{
    [Fact]
    public void Localization_HasFullKeyParityAcrossHuEnDe()
    {
        var keys = LocalizationService.GetAllKeys();
        Assert.NotEmpty(keys);

        foreach (var key in keys)
        {
            Assert.True(LocalizationService.HasKey("en", key), $"Missing EN key: {key}");
            Assert.True(LocalizationService.HasKey("de", key), $"Missing DE key: {key}");
            Assert.False(string.IsNullOrWhiteSpace(LocalizationService.T("hu", key)), $"Empty HU value: {key}");
            Assert.False(string.IsNullOrWhiteSpace(LocalizationService.T("en", key)), $"Empty EN value: {key}");
            Assert.False(string.IsNullOrWhiteSpace(LocalizationService.T("de", key)), $"Empty DE value: {key}");
        }
    }

    [Fact]
    public void NormalizeHelpers_FallbackSafely()
    {
        Assert.Equal("en", LocalizationService.NormalizeLanguage(null));
        Assert.Equal("en", LocalizationService.NormalizeLanguage("en-US"));
        Assert.Equal("hu", LocalizationService.NormalizeLanguage("hu-HU"));
        Assert.Equal("de", LocalizationService.NormalizeLanguage("DE_at"));
        Assert.Equal("en", LocalizationService.NormalizeLanguage("fr"));

        Assert.Equal("Auto", LocalizationService.NormalizeTraySource(null));
        Assert.Equal("Gemini", LocalizationService.NormalizeTraySource("gemini"));
        Assert.Equal("Claude", LocalizationService.NormalizeTraySource("CLAUDE"));

        Assert.Equal("Min", LocalizationService.NormalizeTrayWindow(null));
        Assert.Equal("5h", LocalizationService.NormalizeTrayWindow("5H"));
        Assert.Equal("weekly", LocalizationService.NormalizeTrayWindow("WEEKLY"));
    }

    [Fact]
    public void FormatCountdown_LocalizesShortAndLong()
    {
        var now = new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
        var full = new QuotaBucket();
        var in2d3h = new QuotaBucket { ResetTimeUtc = now.AddDays(2).AddHours(3) };

        Assert.Equal("teljes", HudFormatters.FormatCountdownShort(full, now, "hu"));
        Assert.Equal("full", HudFormatters.FormatCountdownShort(full, now, "en"));
        Assert.Equal("voll", HudFormatters.FormatCountdownShort(full, now, "de"));

        Assert.Equal("2n 3ó", HudFormatters.FormatCountdownShort(in2d3h, now, "hu"));
        Assert.Equal("2d 3h", HudFormatters.FormatCountdownShort(in2d3h, now, "en"));
        Assert.Equal("2T 3h", HudFormatters.FormatCountdownShort(in2d3h, now, "de"));

        Assert.Equal("2n 3ó múlva", HudFormatters.FormatCountdownLong(in2d3h, now, "hu"));
        Assert.Equal("in 2d 3h", HudFormatters.FormatCountdownLong(in2d3h, now, "en"));
        Assert.Equal("in 2T 3h", HudFormatters.FormatCountdownLong(in2d3h, now, "de"));
    }

    [Fact]
    public void TrayMetricResolver_SelectsCorrectSourceAndWindow()
    {
        var usage = new UsageSnapshot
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
                },
                new QuotaGroup
                {
                    Name = "Claude / 3rd-party",
                    Buckets =
                    [
                        new QuotaBucket { Window = "5h", RemainingFraction = 0.90 },
                        new QuotaBucket { Window = "weekly", RemainingFraction = 0.35 }
                    ]
                }
            ]
        };

        Assert.Equal(35, TrayMetricResolver.Resolve(usage, new UserSettings { TrayMetricSource = "Auto", TrayMetricWindow = "Min" }).Percent);
        Assert.Equal(60, TrayMetricResolver.Resolve(usage, new UserSettings { TrayMetricSource = "Gemini", TrayMetricWindow = "Min" }).Percent);
        Assert.Equal(80, TrayMetricResolver.Resolve(usage, new UserSettings { TrayMetricSource = "Gemini", TrayMetricWindow = "5h" }).Percent);
        Assert.Equal(60, TrayMetricResolver.Resolve(usage, new UserSettings { TrayMetricSource = "Gemini", TrayMetricWindow = "weekly" }).Percent);
        Assert.Equal(35, TrayMetricResolver.Resolve(usage, new UserSettings { TrayMetricSource = "Claude", TrayMetricWindow = "Min" }).Percent);
        Assert.Equal(90, TrayMetricResolver.Resolve(usage, new UserSettings { TrayMetricSource = "Claude", TrayMetricWindow = "5h" }).Percent);
        Assert.Equal(35, TrayMetricResolver.Resolve(usage, new UserSettings { TrayMetricSource = "Claude", TrayMetricWindow = "weekly" }).Percent);

        var enTip = TrayMetricResolver.Resolve(usage, new UserSettings { Language = "en", TrayMetricSource = "Gemini", TrayMetricWindow = "5h" }).Tooltip;
        Assert.Contains("Gemini 5h", enTip);
        Assert.True(enTip.Length <= 126);

        var deTip = TrayMetricResolver.Resolve(usage, new UserSettings { Language = "de", TrayMetricSource = "Claude", TrayMetricWindow = "weekly" }).Tooltip;
        Assert.Contains("Claude Wo.", deTip);
    }

    [Fact]
    public void UserSettings_RoundTripAndDefaultsAreBackwardCompatible()
    {
        var opts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        // Legacy JSON missing new fields
        var legacy = JsonSerializer.Deserialize<UserSettings>("{\"themePreference\":\"Dark\"}", opts);
        Assert.NotNull(legacy);
        Assert.Equal("en", legacy!.Language);
        Assert.Equal("Auto", legacy.TrayMetricSource);
        Assert.Equal("Min", legacy.TrayMetricWindow);

        // Full round-trip
        var orig = new UserSettings { Language = "de", TrayMetricSource = "Claude", TrayMetricWindow = "5h" };
        var copy = JsonSerializer.Deserialize<UserSettings>(JsonSerializer.Serialize(orig, opts), opts);
        Assert.NotNull(copy);
        Assert.Equal("de", copy!.Language);
        Assert.Equal("Claude", copy.TrayMetricSource);
        Assert.Equal("5h", copy.TrayMetricWindow);
    }

    [Fact]
    public void GuidanceEffortPlansAndCharts_ReturnDistinctLocalizedStrings()
    {
        var model = new ModelCatalogItem { Name = "Gemini Neon", PlanAvailability = "Pro (fizetős) · Ultra" };
        Assert.NotEqual(
            LocalizationService.GetModelGuidance(model, "hu").WhenToUse,
            LocalizationService.GetModelGuidance(model, "en").WhenToUse);
        Assert.NotEqual(
            LocalizationService.GetModelGuidance(model, "en").WhenToUse,
            LocalizationService.GetModelGuidance(model, "de").WhenToUse);

        var effortsEn = ChartDataBuilder.BuildEffortVisualItems("en");
        var effortsDe = ChartDataBuilder.BuildEffortVisualItems("de");
        Assert.Equal(5, effortsEn.Count);
        Assert.NotEqual(effortsEn[0].Guide.TaskTitleHu, effortsDe[0].Guide.TaskTitleHu);

        var plans = DocsSyncService.BuildPlans(null);
        Assert.NotEqual(
            LocalizationService.BuildLocalizedPlans(plans, "en")[2].QuotaCycleHu,
            LocalizationService.BuildLocalizedPlans(plans, "de")[2].QuotaCycleHu);
    }

    [Fact]
    public void LocalizeCliError_TranslatesEnglishAndLegacyHungarianErrors()
    {
        Assert.Equal("Timed out.", LocalizationService.LocalizeCliError("Időtúllépés.", "en"));
        Assert.Equal("Időtúllépés.", LocalizationService.LocalizeCliError("Timed out.", "hu"));
        Assert.Equal("Zeitüberschreitung.", LocalizationService.LocalizeCliError("Timed out.", "de"));
        Assert.Equal("Failed to fetch account quotas.", LocalizationService.LocalizeCliError("Nem sikerült lekérdezni az egyéni kvótákat.", "en"));
        Assert.Equal("Custom stderr line", LocalizationService.LocalizeCliError("Custom stderr line", "en"));
    }

    [Fact]
    public void TrayMetricResolver_Blocks5hWhenWeeklyIsZero()
    {
        var usage = new UsageSnapshot
        {
            Groups =
            [
                new QuotaGroup
                {
                    Name = "Claude / 3rd-party",
                    Buckets =
                    [
                        new QuotaBucket { Window = "5h", RemainingFraction = 1.0 },
                        new QuotaBucket { Window = "weekly", RemainingFraction = 0.0 }
                    ]
                }
            ]
        };

        var res = TrayMetricResolver.Resolve(usage, new UserSettings
        {
            Language = "en",
            TrayMetricSource = "Claude",
            TrayMetricWindow = "5h"
        });

        Assert.Equal(0, res.Percent);
        Assert.Contains("Claude 5h: 0%", res.Tooltip);
    }

    [Fact]
    public void CreateQuotaIcon_WorksForAllSourcesAndTaskbarThemes()
    {
        foreach (var src in new[] { "Auto", "Gemini", "Claude" })
        {
            foreach (var dark in new[] { true, false })
            {
                IntPtr hIcon = Win32Native.CreateQuotaIcon(75, dark, src);
                Assert.NotEqual(IntPtr.Zero, hIcon);
                Win32Native.DestroyIcon(hIcon);
            }
        }
    }

    [Fact]
    public void Localization_ContainsNoMojibakeSequences()
    {
        string[] markers = ["\u00C3", "\u00C2\u00B7", "\u00E2\u20AC", "\u00E2\u2020", "\u00E2\u0153", "\uFFFD"];
        void AssertClean(string? value, string context)
        {
            if (string.IsNullOrEmpty(value)) return;
            foreach (var marker in markers)
            {
                Assert.False(value.Contains(marker, StringComparison.Ordinal),
                    $"Mojibake marker '{marker}' found in {context}: {value}");
            }
        }

        foreach (var lang in new[] { "hu", "en", "de" })
        {
            foreach (var key in LocalizationService.GetAllKeys())
                AssertClean(LocalizationService.T(lang, key), $"{lang}:{key}");

            foreach (var item in ChartDataBuilder.BuildEffortVisualItems(lang))
            {
                AssertClean(item.Guide.TaskTitleHu, $"{lang}:effort:{item.Guide.TaskTitleHu}");
                AssertClean(item.Guide.QuotaImpactHu, $"{lang}:effort:impact");
                AssertClean(item.Guide.TipHu, $"{lang}:effort:tip");
            }

            var plans = DocsSyncService.BuildPlans(null);
            foreach (var plan in LocalizationService.BuildLocalizedPlans(plans, lang))
            {
                AssertClean(plan.Name, $"{lang}:plan:{plan.Name}");
                AssertClean(plan.QuotaCycleHu, $"{lang}:plan:cycle");
                foreach (var h in plan.HighlightsHu)
                    AssertClean(h, $"{lang}:plan:highlight");
            }
        }
    }
}
