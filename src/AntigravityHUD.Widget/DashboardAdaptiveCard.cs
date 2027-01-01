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

    private const string MidDot = "\u00B7";
    private const string MultSign = "\u00D7";
    private const string EnDash = "\u2013";
    private const string RightArrow = "\u2192";
    private const string RefreshGlyph = "\u21BB";

    public static string BuildTemplateJson(string lang = "en")
    {
        var l = LocalizationService.NormalizeLanguage(lang);
        string lbl5h = LocalizationService.T(l, "tray.win_5h");
        string lblWk = LocalizationService.T(l, "quota.weekly_short");
        string geminiName = LocalizationService.T(l, "widget.gemini_short");
        const string claudeName = "Claude";
        string pad6Uri = WidgetProgressBarRenderer.GetTransparentSpacerDataUri(6);

        var card = new Dictionary<string, object>
        {
            ["type"] = "AdaptiveCard",
            ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
            ["version"] = "1.5",
            ["body"] = new object[]
            {
                // SMALL LAYOUT: clean single status header + 2 radial gauge tiles (Gemini 5h / Claude 5h)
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
                                                ExecuteAction(RefreshGlyph, "refresh", LocalizationService.T(l, "widget.act_refresh_tip"))
                                            }
                                        }
                                    }
                                }
                            }
                        },
                        BuildGaugeRow(
                            BuildGaugeTile($"{geminiName} {lbl5h}", "${gemini5hRing}", "${gemini5hPct}", "${gemini5hColor}", "${gemini5hReset}", "${gemini5hResetColor}", pad6Uri),
                            BuildGaugeTile($"{claudeName} {lbl5h}", "${claude5hRing}", "${claude5hPct}", "${claude5hColor}", "${claude5hReset}", "${claude5hResetColor}", pad6Uri),
                            spacing: "Small")
                    }
                },

                // MEDIUM & LARGE SHARED LAYOUT: Tray-style 2x2 radial gauge grid + clean AI Credits strip
                new Dictionary<string, object>
                {
                    ["type"] = "Container",
                    ["$when"] = "${$host.widgetSize != 'small'}",
                    ["spacing"] = "None",
                    ["items"] = new object[]
                    {
                        // Minimal single-line status bar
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

                        // Row 1: Gemini 5h & Weekly
                        BuildGaugeRow(
                            BuildGaugeTile($"{geminiName} {MidDot} {lbl5h}", "${gemini5hRing}", "${gemini5hPct}", "${gemini5hColor}", "${gemini5hReset}", "${gemini5hResetColor}", pad6Uri),
                            BuildGaugeTile($"{geminiName} {MidDot} {lblWk}", "${geminiWeeklyRing}", "${geminiWeeklyPct}", "${geminiWeeklyColor}", "${geminiWeeklyReset}", "Default", pad6Uri),
                            spacing: "Small"),

                        // Row 2: Claude 5h & Weekly
                        BuildGaugeRow(
                            BuildGaugeTile($"{claudeName} {MidDot} {lbl5h}", "${claude5hRing}", "${claude5hPct}", "${claude5hColor}", "${claude5hReset}", "${claude5hResetColor}", pad6Uri),
                            BuildGaugeTile($"{claudeName} {MidDot} {lblWk}", "${claudeWeeklyRing}", "${claudeWeeklyPct}", "${claudeWeeklyColor}", "${claudeWeeklyReset}", "Default", pad6Uri),
                            spacing: "Small"),

                        // Clean single-line AI Credits strip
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
                                            Text(LocalizationService.T(l, "tray.credits_short"), "Small", true, "Default", isSubtle: false, wrap: false)
                                        }
                                    },
                                    new Dictionary<string, object>
                                    {
                                        ["type"] = "Column",
                                        ["width"] = "auto",
                                        ["verticalContentAlignment"] = "Center",
                                        ["items"] = new object[]
                                        {
                                            Text("${creditsValue}", "Small", true, "Accent", isSubtle: false, wrap: false, align: "Right")
                                        }
                                    }
                                }
                            }
                        ], pad6Uri, spacing: "Small"),

                        // LARGE ONLY: Airy top-3 live model prices card (no effort/banner clutter)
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
                                ], pad6Uri, spacing: "None")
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
            : EnDash;

        var cliVer = string.IsNullOrWhiteSpace(state.Usage.InstalledCliVersion)
            ? $"CLI {EnDash}"
            : $"CLI v{state.Usage.InstalledCliVersion}";

        if (HudFormatters.IsNewerVersion(state.Releases.LatestCliVersion, state.Usage.InstalledCliVersion))
        {
            cliVer = $"CLI {state.Usage.InstalledCliVersion} {RightArrow} {state.Releases.LatestCliVersion}";
        }

        var priceRows = state.Catalog
            .Where(m => m.IsUnlockedOnAccount && m.InputPricePer1M.HasValue && m.OutputPricePer1M.HasValue && m.BlendedPricePer1M.HasValue)
            .OrderBy(m => m.BlendedPricePer1M!.Value)
            .ThenBy(m => m.Name)
            .Take(3)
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
                    ["mult"] = string.Format(CultureInfo.InvariantCulture, "{0:0.0}" + MultSign, mult),
                    ["multColor"] = multColor
                };
            })
            .ToArray();

        string creditsVal = state.Usage.RemainingCredits.HasValue
            ? state.Usage.RemainingCredits.Value.ToString("0.##", CultureInfo.InvariantCulture)
            : EnDash;

        var updatedShort = LocalizationService.Tf(l, "updated.at_time", updatedLocal);
        var headerMeta = !string.IsNullOrWhiteSpace(state.Usage.ErrorMessage)
            ? LocalizationService.T(l, "widget.cli_error")
            : updatedShort;

        var data = new Dictionary<string, object>
        {
            ["statusDot"] = WidgetProgressBarRenderer.GetDotDataUri(statusDotPreset),
            ["updatedShort"] = updatedShort,
            ["headerMeta"] = headerMeta,
            ["cliBadge"] = cliVer,

            ["gemini5hPct"] = g5Pct.HasValue ? $"{g5Pct.Value}%" : EnDash,
            ["gemini5hColor"] = QuotaColor(g5Pct),
            ["gemini5hRing"] = WidgetProgressBarRenderer.GetRadialGaugeDataUri(g5Pct, "gemini"),
            ["gemini5hReset"] = g5Blocked ? LocalizationService.T(l, "quota.weekly_cap_reached") : LocalizationService.FormatCountdownLong(g5, l),
            ["gemini5hResetColor"] = g5Blocked ? "Attention" : "Default",

            ["geminiWeeklyPct"] = gwPct.HasValue ? $"{gwPct.Value}%" : EnDash,
            ["geminiWeeklyColor"] = QuotaColor(gwPct),
            ["geminiWeeklyRing"] = WidgetProgressBarRenderer.GetRadialGaugeDataUri(gwPct, "gemini"),
            ["geminiWeeklyReset"] = LocalizationService.FormatCountdownLong(gw, l),

            ["claude5hPct"] = c5Pct.HasValue ? $"{c5Pct.Value}%" : EnDash,
            ["claude5hColor"] = QuotaColor(c5Pct),
            ["claude5hRing"] = WidgetProgressBarRenderer.GetRadialGaugeDataUri(c5Pct, "claude"),
            ["claude5hReset"] = c5Blocked ? LocalizationService.T(l, "quota.weekly_cap_reached") : LocalizationService.FormatCountdownLong(c5, l),
            ["claude5hResetColor"] = c5Blocked ? "Attention" : "Default",

            ["claudeWeeklyPct"] = cwPct.HasValue ? $"{cwPct.Value}%" : EnDash,
            ["claudeWeeklyColor"] = QuotaColor(cwPct),
            ["claudeWeeklyRing"] = WidgetProgressBarRenderer.GetRadialGaugeDataUri(cwPct, "claude"),
            ["claudeWeeklyReset"] = LocalizationService.FormatCountdownLong(cw, l),

            ["creditsValue"] = creditsVal,
            ["priceRows"] = priceRows
        };

        return JsonSerializer.Serialize(data, JsonOpts);
    }

    private static Dictionary<string, object> BuildGaugeRow(
        Dictionary<string, object> leftTile,
        Dictionary<string, object> rightTile,
        string spacing) => new()
        {
            ["type"] = "ColumnSet",
            ["spacing"] = spacing,
            ["columns"] = new object[]
            {
                new Dictionary<string, object>
                {
                    ["type"] = "Column",
                    ["width"] = "stretch",
                    ["spacing"] = "None",
                    ["items"] = new object[] { leftTile }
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
                    ["items"] = new object[] { rightTile }
                }
            }
        };

    private static Dictionary<string, object> BuildGaugeTile(
        string tileLabel,
        string ringExpr,
        string pctExpr,
        string colorExpr,
        string resetExpr,
        string resetColorExpr,
        string pad6Uri) =>
        PaddedEmphasisCard(
        [
            Text(tileLabel, "Small", false, "Default", isSubtle: true, wrap: false),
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
                            RingImage(ringExpr, 38)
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
                            Text(pctExpr, "Medium", true, colorExpr, isSubtle: false, wrap: false),
                            Text(resetExpr, "Small", false, resetColorExpr, isSubtle: true, wrap: false, spacing: "None")
                        }
                    }
                }
            }
        ], pad6Uri, spacing: "None");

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

    private static Dictionary<string, object> RingImage(string urlExpr, int sizePx) => new()
    {
        ["type"] = "Image",
        ["url"] = urlExpr,
        ["width"] = $"{sizePx}px",
        ["height"] = $"{sizePx}px",
        ["spacing"] = "None"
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
