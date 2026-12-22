using System.Globalization;
using System.Text.Json;
using AntigravityHUD.Models;

namespace AntigravityHUD.WidgetProvider;

internal static class DashboardAdaptiveCard
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = false
    };

    public static string BuildTemplateJson()
    {
        var card = new Dictionary<string, object>
        {
            ["type"] = "AdaptiveCard",
            ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
            ["version"] = "1.5",
            ["body"] = new object[]
            {
                // SMALL LAYOUT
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
                                    ["width"] = "stretch",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        Text("Antigravity HUD", "Default", true, "Accent"),
                                        Text("${updatedShort}", "Small", false, "Default", true)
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
                                                ExecuteAction("↻", "refresh", "Frissítés")
                                            }
                                        }
                                    }
                                }
                            }
                        },
                        new Dictionary<string, object>
                        {
                            ["type"] = "Container",
                            ["style"] = "emphasis",
                            ["spacing"] = "Small",
                            ["items"] = new object[]
                            {
                                MetricRow("Gemini 5ó", "${gemini5hPct}", "${gemini5hColor}", "${gemini5hReset}"),
                                MetricRow("Gemini Heti", "${geminiWeeklyPct}", "${geminiWeeklyColor}", "${geminiWeeklyReset}"),
                                MetricRow("Claude 5ó", "${claude5hPct}", "${claude5hColor}", "${claude5hReset}")
                            }
                        }
                    }
                },

                // MEDIUM & LARGE SHARED HEADER + QUOTAS
                new Dictionary<string, object>
                {
                    ["type"] = "Container",
                    ["$when"] = "${$host.widgetSize != 'small'}",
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
                                    ["width"] = "stretch",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        Text("Antigravity HUD", "Medium", true, "Default"),
                                        Text("${headerMeta}", "Small", false, "Default", true)
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "auto",
                                    ["verticalContentAlignment"] = "Center",
                                    ["items"] = new object[]
                                    {
                                        Text("${cliBadge}", "Small", true, "Accent")
                                    }
                                }
                            }
                        },

                        // 2-column quota cards: Gemini | Claude / 3P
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
                                        new Dictionary<string, object>
                                        {
                                            ["type"] = "Container",
                                            ["style"] = "emphasis",
                                            ["items"] = new object[]
                                            {
                                                Text("Gemini Models", "Small", true, "Accent"),
                                                QuotaStatRow("5 órás", "${gemini5hPct}", "${gemini5hColor}", "${gemini5hReset}"),
                                                QuotaStatRow("Heti", "${geminiWeeklyPct}", "${geminiWeeklyColor}", "${geminiWeeklyReset}")
                                            }
                                        }
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "stretch",
                                    ["items"] = new object[]
                                    {
                                        new Dictionary<string, object>
                                        {
                                            ["type"] = "Container",
                                            ["style"] = "emphasis",
                                            ["items"] = new object[]
                                            {
                                                Text("Claude / 3rd-party", "Small", true, "Accent"),
                                                QuotaStatRow("5 órás", "${claude5hPct}", "${claude5hColor}", "${claude5hReset}"),
                                                QuotaStatRow("Heti", "${claudeWeeklyPct}", "${claudeWeeklyColor}", "${claudeWeeklyReset}")
                                            }
                                        }
                                    }
                                }
                            }
                        },

                        // Recommended combo + AI Credits row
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
                                        Text("${comboSummary}", "Small", true, "Default")
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Column",
                                    ["width"] = "auto",
                                    ["items"] = new object[]
                                    {
                                        Text("${creditsText}", "Small", false, "Default", true)
                                    }
                                }
                            }
                        },

                        // LARGE ONLY: Benchmark Token Pricing Table + Effort Guide + Release Info
                        new Dictionary<string, object>
                        {
                            ["type"] = "Container",
                            ["$when"] = "${$host.widgetSize == 'large'}",
                            ["spacing"] = "Medium",
                            ["separator"] = true,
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
                                            ["width"] = "stretch",
                                            ["items"] = new object[]
                                            {
                                                Text("Modell árak (1M token, élő API)", "Small", true, "Accent")
                                            }
                                        },
                                        new Dictionary<string, object>
                                        {
                                            ["type"] = "Column",
                                            ["width"] = "auto",
                                            ["items"] = new object[]
                                            {
                                                Text("In / Out · Szorzó", "Small", false, "Default", true)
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
                                                    ["items"] = new object[]
                                                    {
                                                        Text("${name}", "Small", true, "Default")
                                                    }
                                                },
                                                new Dictionary<string, object>
                                                {
                                                    ["type"] = "Column",
                                                    ["width"] = "auto",
                                                    ["items"] = new object[]
                                                    {
                                                        Text("${rates}", "Small", false, "Default", true)
                                                    }
                                                },
                                                new Dictionary<string, object>
                                                {
                                                    ["type"] = "Column",
                                                    ["width"] = "40px",
                                                    ["items"] = new object[]
                                                    {
                                                        new Dictionary<string, object>
                                                        {
                                                            ["type"] = "TextBlock",
                                                            ["text"] = "${mult}",
                                                            ["size"] = "Small",
                                                            ["weight"] = "Bolder",
                                                            ["color"] = "${multColor}",
                                                            ["horizontalAlignment"] = "Right",
                                                            ["wrap"] = false
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                },
                                new Dictionary<string, object>
                                {
                                    ["type"] = "Container",
                                    ["style"] = "emphasis",
                                    ["spacing"] = "Small",
                                    ["items"] = new object[]
                                    {
                                        Text("Effort (Thinking = Out ár): Low 0.5–1× · Med 1.5–2× · High 3–4× · XHigh 5–7×", "Small", false, "Default", true),
                                        Text("${releaseBanner}", "Small", true, "Accent")
                                    }
                                }
                            }
                        }
                    }
                }
            },
            ["actions"] = new object[]
            {
                ExecuteAction("↻ Frissítés", "refresh", "Élő kvóták és árak frissítése"),
                ExecuteAction("Teljes HUD ↗", "openHud", "Antigravity HUD megnyitása")
            }
        };

        return JsonSerializer.Serialize(card, JsonOpts);
    }

    public static string BuildDataJson(CachedState state)
    {
        var gemGroup = state.Usage.Groups.FirstOrDefault(g => g.Name.Contains("Gemini", StringComparison.OrdinalIgnoreCase));
        var claudeGroup = state.Usage.Groups.FirstOrDefault(g =>
            g.Name.Contains("Claude", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("GPT", StringComparison.OrdinalIgnoreCase));

        var g5 = gemGroup?.Buckets.FirstOrDefault(b => b.Window == "5h");
        var gw = gemGroup?.Buckets.FirstOrDefault(b => b.Window == "weekly");
        var c5 = claudeGroup?.Buckets.FirstOrDefault(b => b.Window == "5h");
        var cw = claudeGroup?.Buckets.FirstOrDefault(b => b.Window == "weekly");

        var updatedLocal = state.Usage.Groups.Count > 0
            ? state.Usage.FetchedAtUtc.ToLocalTime().ToString("HH:mm")
            : "–";

        var cliVer = string.IsNullOrWhiteSpace(state.Usage.InstalledCliVersion)
            ? "CLI –"
            : $"CLI v{state.Usage.InstalledCliVersion}";

        if (!string.IsNullOrWhiteSpace(state.Releases.LatestCliVersion) &&
            !string.IsNullOrWhiteSpace(state.Usage.InstalledCliVersion) &&
            Version.TryParse(state.Releases.LatestCliVersion.TrimStart('v'), out var lv) &&
            Version.TryParse(state.Usage.InstalledCliVersion.TrimStart('v'), out var cv) &&
            lv > cv)
        {
            cliVer = $"CLI {state.Usage.InstalledCliVersion} → {state.Releases.LatestCliVersion}";
        }

        var priceRows = state.Catalog
            .Where(m => m.IsUnlockedOnAccount && m.InputPricePer1M.HasValue && m.OutputPricePer1M.HasValue && m.BlendedPricePer1M.HasValue)
            .OrderBy(m => m.BlendedPricePer1M!.Value)
            .ThenBy(m => m.Name)
            .Take(6)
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
            ? string.Format(CultureInfo.InvariantCulture, "Napi ajánlott: Orchestrator ({0:0.00}×)", om)
            : "Napi ajánlott: Orchestrator (Neon + Helium)";

        string creditsText = state.Usage.RemainingCredits.HasValue
            ? $"AI Kredit: {state.Usage.RemainingCredits.Value:0.##}"
            : "AI Kredit: –";

        string releaseBanner = !string.IsNullOrWhiteSpace(state.Releases.LatestModelVersion)
            ? $"Új: {state.Releases.LatestModelVersion} ({state.Releases.LatestModelDate})"
            : "Naprakész katalógus";

        var data = new Dictionary<string, object>
        {
            ["updatedShort"] = $"Frissítve: {updatedLocal}",
            ["headerMeta"] = !string.IsNullOrWhiteSpace(state.Usage.ErrorMessage)
                ? "Figyelem: CLI hiba"
                : $"Frissítve: {updatedLocal} · Személyes fiók",
            ["cliBadge"] = cliVer,
            ["gemini5hPct"] = g5 is not null ? $"{g5.RemainingPercent}%" : "–",
            ["gemini5hColor"] = QuotaColor(g5?.RemainingPercent),
            ["gemini5hReset"] = FormatCountdown(g5),
            ["geminiWeeklyPct"] = gw is not null ? $"{gw.RemainingPercent}%" : "–",
            ["geminiWeeklyColor"] = QuotaColor(gw?.RemainingPercent),
            ["geminiWeeklyReset"] = FormatCountdown(gw),
            ["claude5hPct"] = c5 is not null ? $"{c5.RemainingPercent}%" : "–",
            ["claude5hColor"] = QuotaColor(c5?.RemainingPercent),
            ["claude5hReset"] = FormatCountdown(c5),
            ["claudeWeeklyPct"] = cw is not null ? $"{cw.RemainingPercent}%" : "–",
            ["claudeWeeklyColor"] = QuotaColor(cw?.RemainingPercent),
            ["claudeWeeklyReset"] = FormatCountdown(cw),
            ["comboSummary"] = comboSummary,
            ["creditsText"] = creditsText,
            ["releaseBanner"] = releaseBanner,
            ["priceRows"] = priceRows
        };

        return JsonSerializer.Serialize(data, JsonOpts);
    }

    private static Dictionary<string, object> Text(
        string text,
        string size = "Default",
        bool bolder = false,
        string color = "Default",
        bool isSubtle = false) => new()
        {
            ["type"] = "TextBlock",
            ["text"] = text,
            ["size"] = size,
            ["weight"] = bolder ? "Bolder" : "Default",
            ["color"] = color,
            ["isSubtle"] = isSubtle,
            ["wrap"] = true,
            ["spacing"] = "None"
        };

    private static Dictionary<string, object> ExecuteAction(string title, string verb, string tooltip) => new()
    {
        ["type"] = "Action.Execute",
        ["title"] = title,
        ["verb"] = verb,
        ["tooltip"] = tooltip
    };

    private static Dictionary<string, object> MetricRow(string label, string pctExpr, string colorExpr, string resetExpr) => new()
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
                    Text(label, "Small", false, "Default", true)
                }
            },
            new Dictionary<string, object>
            {
                ["type"] = "Column",
                ["width"] = "auto",
                ["items"] = new object[]
                {
                    new Dictionary<string, object>
                    {
                        ["type"] = "TextBlock",
                        ["text"] = pctExpr,
                        ["size"] = "Small",
                        ["weight"] = "Bolder",
                        ["color"] = colorExpr,
                        ["horizontalAlignment"] = "Right",
                        ["spacing"] = "None"
                    }
                }
            }
        }
    };

    private static Dictionary<string, object> QuotaStatRow(string label, string pctExpr, string colorExpr, string resetExpr) => new()
    {
        ["type"] = "ColumnSet",
        ["spacing"] = "Small",
        ["columns"] = new object[]
        {
            new Dictionary<string, object>
            {
                ["type"] = "Column",
                ["width"] = "stretch",
                ["verticalContentAlignment"] = "Center",
                ["items"] = new object[]
                {
                    Text(label, "Small", false, "Default"),
                    Text(resetExpr, "Small", false, "Default", true)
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
                        ["type"] = "TextBlock",
                        ["text"] = pctExpr,
                        ["size"] = "Large",
                        ["weight"] = "Bolder",
                        ["color"] = colorExpr,
                        ["horizontalAlignment"] = "Right",
                        ["spacing"] = "None"
                    }
                }
            }
        }
    };

    private static string QuotaColor(int? percent)
    {
        if (!percent.HasValue) return "Accent";
        if (percent.Value >= 50) return "Good";
        if (percent.Value >= 20) return "Warning";
        return "Attention";
    }

    private static string FormatCountdown(QuotaBucket? b)
    {
        if (b is null) return "–";
        if (!b.HasActiveReset) return "Teljes";
        var rem = b.ResetTimeUtc!.Value - DateTimeOffset.UtcNow;
        if (rem.TotalSeconds <= 0) return "Reset hamarosan";
        if (rem.TotalDays >= 1) return $"{(int)rem.TotalDays}n {rem.Hours}ó múlva";
        if (rem.TotalHours >= 1) return $"{(int)rem.TotalHours}ó {rem.Minutes}p múlva";
        return $"{Math.Max(1, (int)rem.TotalMinutes)}p múlva";
    }
}
