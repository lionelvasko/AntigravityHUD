using System.Globalization;
using System.Text.Json;
using AntigravityHUD.Shared.Formatting;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;

namespace AntigravityHUD.WidgetProvider;

internal static class DashboardAdaptiveCard
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = false
    };

    public static string BuildTemplateJson(string lang = "en")
    {
        var l = LocalizationService.NormalizeLanguage(lang);
        string lbl5h = LocalizationService.T(l, "quota.5h_short");
        string lblWk = LocalizationService.T(l, "quota.weekly_short");
        string geminiShort = LocalizationService.T(l, "widget.gemini_short");
        string claudeShort = LocalizationService.T(l, "widget.claude_short");
        string pad6Uri = WidgetProgressBarRenderer.GetTransparentSpacerDataUri(6);

        var card = new Dictionary<string, object>
        {
            ["type"] = "AdaptiveCard",
            ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
            ["version"] = "1.5",
            ["body"] = new object[]
            {
                // SMALL LAYOUT (no duplicate title; Win11 frame renders icon + app name)
                new Dictionary<string, object>
                {
                    ["type"] = "Container",
                    ["$when"] = "${$host.widgetSize == 'small'}",
                    ["spacing"] = "None",
                    ["items"] = new object[]
                    {
                        new Dictionary<string, object>
                        {
                            ["type"] = "ColumnSet",
                            ["columns"] = new object[]
                            {
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "auto",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        DotImage("${statusDot}", 8)
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "stretch",
                                    ["spacing"] = "Small",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        Text("${updatedShort}", "Small", false, "Default", isSubtle: true, wrap: false)
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "auto",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        new Dictionary<string, object>
                                        {
                                            ["type"] = "ActionSet",
                                            ["actions"] = new object[]
                                            {
                                                ExecuteAction("↻", "refresh", LocalizationService.T(l, "widget.act_refresh_tip"))
                                            }
                                        }
                                    }
                                }
                            }
                        },
                        PaddedEmphasisCard(
                        [
                            CompactQuotaBarRow($"{geminiShort} {LocalizationService.T(l, "tray.win_5h")}", "${gemini5hPct}", "${gemini5hColor}", "${gemini5hBar}", spacing: "None"),
                            CompactQuotaBarRow($"{geminiShort} {LocalizationService.T(l, "tray.win_weekly")}", "${geminiWeeklyPct}", "${geminiWeeklyColor}", "${geminiWeeklyBar}", spacing: "Small"),
                            CompactQuotaBarRow($"Claude {LocalizationService.T(l, "tray.win_5h")}", "${claude5hPct}", "${claude5hColor}", "${claude5hBar}", spacing: "Small")
                        ], pad6Uri, spacing: "Small")
                    }
                },

                // MEDIUM & LARGE SHARED LAYOUT (no duplicate title)
                new Dictionary<string, object>
                {
                    ["type"] = "Container",
                    ["$when"] = "${$host.widgetSize != 'small'}",
                    ["spacing"] = "None",
                    ["items"] = new object[]
                    {
                        // Compact single-line status bar
                        new Dictionary<string, object>
                        {
                            ["type"] = "ColumnSet",
                            ["spacing"] = "None",
                            ["columns"] = new object[]
                            {
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "auto",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        DotImage("${statusDot}", 8)
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "stretch",
                                    ["spacing"] = "Small",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        Text("${headerMeta}", "Small", false, "Default", isSubtle: true, wrap: false)
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "auto",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        Text("${cliBadge}", "Small", true, "Accent", isSubtle: false, wrap: false, align: "Right")
                                    }
                                }
                            }
                        },

                        // 2-column quota cards with crisp 8px gutter
                        new Dictionary<string, object>
                        {
                            ["type"] = "ColumnSet",
                            ["spacing"] = "Small",
                            ["columns"] = new object[]
                            {
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "stretch",
                                    ["items"] = new object[]
                                    {
                                        BuildProviderCard(
                                            geminiShort,
                                            WidgetProgressBarRenderer.GetDotDataUri("gemini"),
                                            lbl5h, "${gemini5hPct}", "${gemini5hColor}", "${gemini5hBar}", "${gemini5hReset}",
                                            lblWk, "${geminiWeeklyPct}", "${geminiWeeklyColor}", "${geminiWeeklyBar}", "${geminiWeeklyReset}",
                                            pad6Uri)
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "8px",
                                    ["spacing"] = "None",
                                    ["items"] = Array.Empty<object>()
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "stretch",
                                    ["spacing"] = "None",
                                    ["items"] = new object[]
                                    {
                                        BuildProviderCard(
                                            claudeShort,
                                            WidgetProgressBarRenderer.GetDotDataUri("claude"),
                                            lbl5h, "${claude5hPct}", "${claude5hColor}", "${claude5hBar}", "${claude5hReset}",
                                            lblWk, "${claudeWeeklyPct}", "${claudeWeeklyColor}", "${claudeWeeklyBar}", "${claudeWeeklyReset}",
                                            pad6Uri)
                                    }
                                }
                            }
                        },

                        // Compact summary strip
                        PaddedEmphasisCard(
                        [
                            new Dictionary<string, object>
                            {
                                ["type"] = "ColumnSet",
                                ["spacing"] = "None",
                                ["columns"] = new object[]
                                {
                                    new Dictionary<string, object>
                                    {
                                        ["type"] = "Column",
                                        ["width"] = "stretch",
                                        ["verticalContentAlignment"] = "Center",
                                        ["items"] = new object[]
                                        {
                                            Text("${comboSummary}", "Small", true, "Default", isSubtle: false, wrap: false)
                                        }
                                    },
                                    new Dictionary<string, object>
                                    {
                                        ["type"] = "Column",
                                        ["width"] = "auto",
                                        ["verticalContentAlignment"] = "Center",
                                        ["items"] = new object[]
                                        {
                                            Text("${creditsText}", "Small", false, "Default", isSubtle: true, wrap: false, align: "Right")
                                        }
                                    }
                                }
                            }
                        ], pad6Uri, spacing: "Small"),

                        // LARGE ONLY: Clean Live Pricing Card + Compact 2-line Footer
                        new Dictionary<string, object>
                        {
                            ["type"] = "Container",
                            ["$when"] = "${$host.widgetSize == 'large'}",
                            ["spacing"] = "Small",
                            ["items"] = new object[]
                            {
                                PaddedEmphasisCard(
                                [
                                    new Dictionary<string, object>
                                    {
                                        ["type"] = "ColumnSet",
                                        ["spacing"] = "None",
                                        ["columns"] = new object[]
                                        {
                                            new Dictionary<string, object>
                                            {
                                                ["type"] = "Column",
                                                ["width"] = "stretch",
                                                ["items"] = new object[]
                                                {
                                                    Text(LocalizationService.T(l, "widget.pricing_title"), "Small", true, "Accent", isSubtle: false, wrap: false)
                                                }
                                            },
                                            new Dictionary<string, object>
                                            {
                                                ["type"] = "Column",
                                                ["width"] = "auto",
                                                ["items"] = new object[]
                                                {
                                                    Text(LocalizationService.T(l, "widget.pricing_rates_hdr"), "Small", false, "Default", isSubtle: true, wrap: false, align: "Right")
                                                }
                                            },
                                            new Dictionary<string, object>
                                            {
                                                ["type"] = "Column",
                                                ["width"] = "46px",
                                                ["spacing"] = "Small",
                                                ["items"] = new object[]
                                                {
                                                    Text(LocalizationService.T(l, "widget.pricing_mult_hdr"), "Small", false, "Default", isSubtle: true, wrap: false, align: "Right")
                                                }
                                            }
                                        }
                                    },
                                    new Dictionary<string, object>
                                    {
                                        ["type"] = "Container",
                                        ["$data"] = "${priceRows}",
                                        ["spacing"] = "Small",
                                        ["items"] = new object[]
                                        {
                                            new Dictionary<string, object>
                                            {
                                                ["type"] = "ColumnSet",
                                                ["spacing"] = "None",
                                                ["columns"] = new object[]
                                                {
                                                    new Dictionary<string, object>
                                                    {
                                                        ["type"] = "Column",
                                                        ["width"] = "stretch",
                                                        ["verticalContentAlignment"] = "Center",
                                                        ["items"] = new object[]
                                                        {
                                                            Text("${name}", "Small", true, "Default", isSubtle: false, wrap: false)
                                                        }
                                                    },
                                                    new Dictionary<string, object>
                                                    {
                                                        ["type"] = "Column",
                                                        ["width"] = "auto",
                                                        ["verticalContentAlignment"] = "Center",
                                                        ["items"] = new object[]
                                                        {
                                                            Text("${rates}", "Small", false, "Default", isSubtle: true, wrap: false, align: "Right")
                                                        }
                                                    },
                                                    new Dictionary<string, object>
                                                    {
                                                        ["type"] = "Column",
                                                        ["width"] = "46px",
                                                        ["spacing"] = "Small",
                                                        ["verticalContentAlignment"] = "Center",
                                                        ["items"] = new object[]
                                                        {
                                                            Text("${mult}", "Small", true, "${multColor}", isSubtle: false, wrap: false, align: "Right")
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                ], pad6Uri, spacing: "None"),

                                // Clean compact 2-line footer (never breaks mid-number)
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Container",
                                    ["spacing"] = "Small",
                                    ["items"] = new object[]
                                    {
                                        Text(LocalizationService.T(l, "widget.effort_compact"), "Small", false, "Default", isSubtle: true, wrap: false),
                                        new Dictionary<string, object>
                                        {
                                            ["type"] = "ColumnSet",
                                            ["spacing"] = "Small",
                                            ["columns"] = new object[]
                                            {
                                                new Dictionary<string, object>
                                                {
                                                    ["type"] = "Column",
                                                    ["width"] = "auto",
                                                    ["verticalContentAlignment"] = "Center",
                                                    ["items"] = new object[]
                                                    {
                                                        DotImage(WidgetProgressBarRenderer.GetDotDataUri("accent"), 7)
                                                    }
                                                },
                                                new Dictionary<string, object>
                                                {
                                                    ["type"] = "Column",
                                                    ["width"] = "stretch",
                                                    ["spacing"] = "Small",
                                                    ["verticalContentAlignment"] = "Center",
                                                    ["items"] = new object[]
                                                    {
                                                        Text("${releaseBanner}", "Small", true, "Accent", isSubtle: false, wrap: false)
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            },
            ["actions"] = new object[]
            {
                ExecuteAction(
                    LocalizationService.T(l, "widget.act_refresh"),
                    "refresh",
                    LocalizationService.T(l, "widget.act_refresh_tip")),
                ExecuteAction(
                    LocalizationService.T(l, "widget.act_open_hud"),
                    "openHud",
                    LocalizationService.T(l, "widget.act_open_hud_tip"))
            }
        };

        return JsonSerializer.Serialize(card, JsonOpts);
    }

    public static string BuildDataJson(CachedState state, string lang = "en")
    {
        var l = LocalizationService.NormalizeLanguage(lang);

        var gemGroup = state.Usage.Groups.FirstOrDefault(g => g.Name.Contains("Gemini", StringComparison.OrdinalIgnoreCase));
        var claudeGroup = state.Usage.Groups.FirstOrDefault(g =>
            g.Name.Contains("Claude", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("GPT", StringComparison.OrdinalIgnoreCase) ||
            !g.Name.Contains("Gemini", StringComparison.OrdinalIgnoreCase));

        var g5 = gemGroup?.Buckets.FirstOrDefault(b => b.Window == "5h");
        var gw = gemGroup?.Buckets.FirstOrDefault(b => b.Window == "weekly");
        var c5 = claudeGroup?.Buckets.FirstOrDefault(b => b.Window == "5h");
        var cw = claudeGroup?.Buckets.FirstOrDefault(b => b.Window == "weekly");

        int? g5Pct = gemGroup is not null && g5 is not null ? HudFormatters.GetEffectiveRemainingPercent(gemGroup, g5) : null;
        int? gwPct = gemGroup is not null && gw is not null ? HudFormatters.GetEffectiveRemainingPercent(gemGroup, gw) : null;
        int? c5Pct = claudeGroup is not null && c5 is not null ? HudFormatters.GetEffectiveRemainingPercent(claudeGroup, c5) : null;
        int? cwPct = claudeGroup is not null && cw is not null ? HudFormatters.GetEffectiveRemainingPercent(claudeGroup, cw) : null;

        bool g5Blocked = gemGroup is not null && g5 is not null && HudFormatters.IsBucketBlockedByWeeklyCap(gemGroup, g5);
        bool c5Blocked = claudeGroup is not null && c5 is not null && HudFormatters.IsBucketBlockedByWeeklyCap(claudeGroup, c5);

        int? lowest = null;
        foreach (var pct in new[] { g5Pct, gwPct, c5Pct, cwPct })
        {
            if (!pct.HasValue) continue;
            lowest = !lowest.HasValue ? pct.Value : Math.Min(lowest.Value, pct.Value);
        }

        string statusDotPreset = !string.IsNullOrWhiteSpace(state.Usage.ErrorMessage)
            ? "warn"
            : !lowest.HasValue
                ? "accent"
                : lowest.Value >= 50
                    ? "good"
                    : lowest.Value >= 20
                        ? "warn"
                        : "danger";

        var updatedLocal = state.Usage.Groups.Count > 0
            ? state.Usage.FetchedAtUtc.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture)
            : "–";

        var cliVer = string.IsNullOrWhiteSpace(state.Usage.InstalledCliVersion)
            ? "CLI –"
            : $"CLI v{state.Usage.InstalledCliVersion}";

        if (HudFormatters.IsNewerVersion(state.Releases.LatestCliVersion, state.Usage.InstalledCliVersion))
        {
            cliVer = $"CLI {state.Usage.InstalledCliVersion} → {state.Releases.LatestCliVersion}";
        }

        var priceRows = state.Catalog
            .Where(m => m.IsUnlockedOnAccount && m.InputPricePer1M.HasValue && m.OutputPricePer1M.HasValue && m.BlendedPricePer1M.HasValue)
            .OrderBy(m => m.BlendedPricePer1M!.Value)
            .ThenBy(m => m.Name)
            .Take(5)
            .Select(m =>
            {
                double mult = m.RelativeQuotaMultiplier ?? 1.0;
                string multColor = mult <= 1.15 ? "Good" : mult <= 2.1 ? "Warning" : "Attention";
                string shortName = m.Name
                    .Replace(" (thinking)", "", StringComparison.OrdinalIgnoreCase)
                    .Replace("Gemini ", "", StringComparison.OrdinalIgnoreCase)
                    .Replace("Claude ", "C. ", StringComparison.OrdinalIgnoreCase);

                return new Dictionary<string, object>
                {
                    ["name"] = shortName,
                    ["rates"] = string.Format(
                        CultureInfo.InvariantCulture,
                        "${0:0.##} / ${1:0.##}",
                        m.InputPricePer1M!.Value,
                        m.OutputPricePer1M!.Value),
                    ["mult"] = string.Format(CultureInfo.InvariantCulture, "{0:0.0}×", mult),
                    ["multColor"] = multColor
                };
            })
            .ToArray();

        var orch = state.Catalog.FirstOrDefault(m => m.Name.Contains("Orchestrator", StringComparison.OrdinalIgnoreCase));
        string comboSummary = orch?.RelativeQuotaMultiplier is double om
            ? LocalizationService.Tf(l, "widget.combo_recommended", om.ToString("0.00", CultureInfo.InvariantCulture))
            : LocalizationService.T(l, "widget.combo_fallback");

        string creditsVal = state.Usage.RemainingCredits.HasValue
            ? state.Usage.RemainingCredits.Value.ToString("0.##", CultureInfo.InvariantCulture)
            : "–";
        string creditsText = LocalizationService.Tf(l, "widget.ai_credits", creditsVal);

        string releaseBanner = !string.IsNullOrWhiteSpace(state.Releases.LatestModelVersion)
            ? $"{LocalizationService.T(l, "banner.new_prefix")}{state.Releases.LatestModelVersion}" +
              (string.IsNullOrWhiteSpace(state.Releases.LatestModelDate) ? "" : $" ({state.Releases.LatestModelDate})")
            : LocalizationService.T(l, "banner.up_to_date");

        var updatedShort = LocalizationService.Tf(l, "updated.at_time", updatedLocal);
        var headerMeta = !string.IsNullOrWhiteSpace(state.Usage.ErrorMessage)
            ? LocalizationService.T(l, "widget.cli_error")
            : $"{updatedShort} · {LocalizationService.T(l, "widget.personal_account")}";

        var data = new Dictionary<string, object>
        {
            ["statusDot"] = WidgetProgressBarRenderer.GetDotDataUri(statusDotPreset),
            ["updatedShort"] = updatedShort,
            ["headerMeta"] = headerMeta,
            ["cliBadge"] = cliVer,

            ["gemini5hPct"] = g5Pct.HasValue ? $"{g5Pct.Value}%" : "–",
            ["gemini5hColor"] = QuotaColor(g5Pct),
            ["gemini5hBar"] = WidgetProgressBarRenderer.GetProgressBarDataUri(g5Pct),
            ["gemini5hReset"] = g5Blocked ? LocalizationService.T(l, "quota.weekly_cap_reached") : LocalizationService.FormatCountdownLong(g5, l),

            ["geminiWeeklyPct"] = gwPct.HasValue ? $"{gwPct.Value}%" : "–",
            ["geminiWeeklyColor"] = QuotaColor(gwPct),
            ["geminiWeeklyBar"] = WidgetProgressBarRenderer.GetProgressBarDataUri(gwPct),
            ["geminiWeeklyReset"] = LocalizationService.FormatCountdownLong(gw, l),

            ["claude5hPct"] = c5Pct.HasValue ? $"{c5Pct.Value}%" : "–",
            ["claude5hColor"] = QuotaColor(c5Pct),
            ["claude5hBar"] = WidgetProgressBarRenderer.GetProgressBarDataUri(c5Pct),
            ["claude5hReset"] = c5Blocked ? LocalizationService.T(l, "quota.weekly_cap_reached") : LocalizationService.FormatCountdownLong(c5, l),

            ["claudeWeeklyPct"] = cwPct.HasValue ? $"{cwPct.Value}%" : "–",
            ["claudeWeeklyColor"] = QuotaColor(cwPct),
            ["claudeWeeklyBar"] = WidgetProgressBarRenderer.GetProgressBarDataUri(cwPct),
            ["claudeWeeklyReset"] = LocalizationService.FormatCountdownLong(cw, l),

            ["comboSummary"] = comboSummary,
            ["creditsText"] = creditsText,
            ["releaseBanner"] = releaseBanner,
            ["priceRows"] = priceRows
        };

        return JsonSerializer.Serialize(data, JsonOpts);
    }

    private static Dictionary<string, object> BuildProviderCard(
        string providerName,
        string dotDataUri,
        string lbl5h, string pct5h, string color5h, string bar5h, string reset5h,
        string lblWk, string pctWk, string colorWk, string barWk, string resetWk,
        string pad6Uri) =>
        PaddedEmphasisCard(
        [
            new Dictionary<string, object>
            {
                ["type"] = "ColumnSet",
                ["spacing"] = "None",
                ["columns"] = new object[]
                {
                    new Dictionary<string, object>
                    {
                        ["type"] = "Column",
                        ["width"] = "auto",
                        ["verticalContentAlignment"] = "Center",
                        ["items"] = new object[]
                        {
                            DotImage(dotDataUri, 8)
                        }
                    },
                    new Dictionary<string, object>
                    {
                        ["type"] = "Column",
                        ["width"] = "stretch",
                        ["spacing"] = "Small",
                        ["verticalContentAlignment"] = "Center",
                        ["items"] = new object[]
                        {
                            Text(providerName, "Small", true, "Default", isSubtle: false, wrap: false)
                        }
                    }
                }
            },
            QuotaBlock(lbl5h, pct5h, color5h, bar5h, reset5h, separator: false),
            QuotaBlock(lblWk, pctWk, colorWk, barWk, resetWk, separator: true)
        ], pad6Uri, spacing: "None");

    private static Dictionary<string, object> QuotaBlock(
        string label,
        string pctExpr,
        string colorExpr,
        string barExpr,
        string resetExpr,
        bool separator) => new()
        {
            ["type"] = "Container",
            ["spacing"] = "Small",
            ["separator"] = separator,
            ["items"] = new object[]
            {
                new Dictionary<string, object>
                {
                    ["type"] = "ColumnSet",
                    ["spacing"] = "None",
                    ["columns"] = new object[]
                    {
                        new Dictionary<string, object>
                        {
                            ["type"] = "Column",
                            ["width"] = "stretch",
                            ["verticalContentAlignment"] = "Center",
                            ["items"] = new object[]
                            {
                                Text(label, "Small", false, "Default", isSubtle: false, wrap: false)
                            }
                        },
                        new Dictionary<string, object>
                        {
                            ["type"] = "Column",
                            ["width"] = "auto",
                            ["verticalContentAlignment"] = "Center",
                            ["items"] = new object[]
                            {
                                Text(pctExpr, "Medium", true, colorExpr, isSubtle: false, wrap: false, align: "Right")
                            }
                        }
                    }
                },
                BarImage(barExpr, heightPx: 6, spacing: "Small"),
                Text(resetExpr, "Small", false, "Default", isSubtle: true, wrap: false, spacing: "Small")
            }
        };

    private static Dictionary<string, object> CompactQuotaBarRow(
        string label,
        string pctExpr,
        string colorExpr,
        string barExpr,
        string spacing) => new()
        {
            ["type"] = "Container",
            ["spacing"] = spacing,
            ["items"] = new object[]
            {
                new Dictionary<string, object>
                {
                    ["type"] = "ColumnSet",
                    ["spacing"] = "None",
                    ["columns"] = new object[]
                    {
                        new Dictionary<string, object>
                        {
                            ["type"] = "Column",
                            ["width"] = "stretch",
                            ["verticalContentAlignment"] = "Center",
                            ["items"] = new object[]
                            {
                                Text(label, "Small", false, "Default", isSubtle: true, wrap: false)
                            }
                        },
                        new Dictionary<string, object>
                        {
                            ["type"] = "Column",
                            ["width"] = "auto",
                            ["verticalContentAlignment"] = "Center",
                            ["items"] = new object[]
                            {
                                Text(pctExpr, "Small", true, colorExpr, isSubtle: false, wrap: false, align: "Right")
                            }
                        }
                    }
                },
                BarImage(barExpr, heightPx: 5, spacing: "None")
            }
        };

    /// <summary>
    /// Wraps an emphasis container with transparent spacer rows and 8px side columns so
    /// Windows 11 Widgets Board (which applies ~0px padding to emphasis cards) always has
    /// crisp, balanced Fluent breathing room in both Dark and Light themes.
    /// </summary>
    private static Dictionary<string, object> PaddedEmphasisCard(
        object[] innerItems,
        string vPadUri,
        string spacing = "Small") => new()
        {
            ["type"] = "Container",
            ["style"] = "emphasis",
            ["spacing"] = spacing,
            ["items"] = new object[]
            {
                SpacerImage(vPadUri, 6),
                new Dictionary<string, object>
                {
                    ["type"] = "ColumnSet",
                    ["spacing"] = "None",
                    ["columns"] = new object[]
                    {
                        new Dictionary<string, object>
                        {
                            ["type"] = "Column",
                            ["width"] = "8px",
                            ["spacing"] = "None",
                            ["items"] = Array.Empty<object>()
                        },
                        new Dictionary<string, object>
                        {
                            ["type"] = "Column",
                            ["width"] = "stretch",
                            ["spacing"] = "None",
                            ["items"] = innerItems
                        },
                        new Dictionary<string, object>
                        {
                            ["type"] = "Column",
                            ["width"] = "8px",
                            ["spacing"] = "None",
                            ["items"] = Array.Empty<object>()
                        }
                    }
                },
                SpacerImage(vPadUri, 6)
            }
        };

    private static Dictionary<string, object> SpacerImage(string uri, int heightPx) => new()
    {
        ["type"] = "Image",
        ["url"] = uri,
        ["width"] = "1px",
        ["height"] = $"{heightPx}px",
        ["spacing"] = "None"
    };

    private static Dictionary<string, object> DotImage(string urlOrExpr, int sizePx) => new()
    {
        ["type"] = "Image",
        ["url"] = urlOrExpr,
        ["width"] = $"{sizePx}px",
        ["height"] = $"{sizePx}px",
        ["spacing"] = "None"
    };

    private static Dictionary<string, object> BarImage(string urlExpr, int heightPx, string spacing) => new()
    {
        ["type"] = "Image",
        ["url"] = urlExpr,
        ["size"] = "Stretch",
        ["height"] = $"{heightPx}px",
        ["spacing"] = spacing
    };

    private static Dictionary<string, object> Text(
        string text,
        string size = "Default",
        bool bolder = false,
        string color = "Default",
        bool isSubtle = false,
        bool wrap = true,
        string align = "Left",
        string spacing = "None") => new()
        {
            ["type"] = "TextBlock",
            ["text"] = text,
            ["size"] = size,
            ["weight"] = bolder ? "Bolder" : "Default",
            ["color"] = color,
            ["isSubtle"] = isSubtle,
            ["wrap"] = wrap,
            ["horizontalAlignment"] = align,
            ["spacing"] = spacing
        };

    private static Dictionary<string, object> ExecuteAction(string title, string verb, string tooltip) => new()
    {
        ["type"] = "Action.Execute",
        ["title"] = title,
        ["verb"] = verb,
        ["tooltip"] = tooltip
    };

    private static string QuotaColor(int? percent)
    {
        if (!percent.HasValue) return "Accent";
        if (percent.Value >= 50) return "Good";
        if (percent.Value >= 20) return "Warning";
        return "Attention";
    }
}
