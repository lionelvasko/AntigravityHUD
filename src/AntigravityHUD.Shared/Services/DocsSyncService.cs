using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using AntigravityHUD.Shared.Models;

namespace AntigravityHUD.Shared.Services;

public sealed partial class DocsSyncService
{
    private const string ReleasesUrl = "https://antigravity.google/api/releases.json";
    private const string ModelsMdUrl = "https://antigravity.google/docs/models.md";
    private const string PlansMdUrl = "https://antigravity.google/docs/plans.md";
    private const string OpenRouterModelsUrl = "https://openrouter.ai/api/v1/models";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    static DocsSyncService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd($"AntigravityHUD/{AppUpdateService.GetCurrentAppVersion()}");
    }

    public async Task<bool> SyncLiveDocsAsync(CachedState state, bool force = false, CancellationToken ct = default)
    {
        bool anyChanged = false;

        var relTask = FetchWithEtagAsync(ReleasesUrl, state.DocsETags, force, ct);
        var modelsTask = FetchWithEtagAsync(ModelsMdUrl, state.DocsETags, force, ct);
        var plansTask = FetchWithEtagAsync(PlansMdUrl, state.DocsETags, force, ct);
        var pricingTask = FetchOpenRouterPricingAsync(state.DocsETags, force, ct);

        await Task.WhenAll(relTask, modelsTask, plansTask, pricingTask);

        string? relBody = relTask.Result;
        string? modelsBody = modelsTask.Result;
        string? plansBody = plansTask.Result;
        Dictionary<string, OpenRouterPriceInfo>? livePrices = pricingTask.Result;

        if (!string.IsNullOrWhiteSpace(relBody))
        {
            ParseReleasesJson(relBody, state.Releases);
            anyChanged = true;
        }

        if (!string.IsNullOrWhiteSpace(modelsBody) || state.Catalog.Count == 0 || state.Usage.AvailableModels.Count > 0)
        {
            // Keep previously fetched live prices if OpenRouter returned 304/offline
            var prevByName = state.Catalog.ToDictionary(c => c.Name, c => c, StringComparer.OrdinalIgnoreCase);
            var merged = BuildModelCatalog(modelsBody, state.Releases, state.Usage);
            if (merged.Count > 0)
            {
                foreach (var m in merged)
                {
                    if (prevByName.TryGetValue(m.Name, out var prev) && prev.IsLivePriced)
                    {
                        m.InputPricePer1M = prev.InputPricePer1M;
                        m.OutputPricePer1M = prev.OutputPricePer1M;
                        m.CacheReadPricePer1M = prev.CacheReadPricePer1M;
                        m.IsLivePriced = true;
                    }
                }
                state.Catalog = merged;
                anyChanged = true;
            }
        }

        if (state.Catalog.Count > 0)
        {
            ApplyModelPricing(state.Catalog, livePrices);
            if (livePrices is { Count: > 0 })
            {
                state.PricingFetchedAtUtc = DateTimeOffset.UtcNow;
                anyChanged = true;
            }
        }

        if (!string.IsNullOrWhiteSpace(plansBody) || state.Plans.Count == 0)
        {
            state.Plans = BuildPlans(plansBody);
            anyChanged = true;
        }

        if (relBody is not null || modelsBody is not null || plansBody is not null || livePrices is not null || force)
        {
            state.DocsFetchedAtUtc = DateTimeOffset.UtcNow;
        }

        return anyChanged;
    }

    public void RefreshCatalogUnlockFlags(CachedState state)
    {
        if (state.Catalog.Count == 0)
        {
            state.Catalog = BuildModelCatalog(null, state.Releases, state.Usage);
            ApplyModelPricing(state.Catalog, null);
            return;
        }

        var available = state.Usage.AvailableModels;
        foreach (var item in state.Catalog)
        {
            ApplyAccountUnlock(item, available);
        }
        if (state.Catalog.Any(c => !c.InputPricePer1M.HasValue))
            ApplyModelPricing(state.Catalog, null);
        SortCatalog(state.Catalog);
    }

    public static List<EffortGuideItem> BuildEffortGuide() =>
    [
        new()
        {
            TaskTitleHu = "Gyors javítás és apróságok",
            ExamplesHu = "Elírás, átnevezés, boilerplate, egyszerű kérdés, rövid script",
            RecommendedModel = "Gemini Helium / Hydrogen",
            EffortLevel = "Low",
            QuotaImpactHu = "Minimális kvótaigény",
            QuotaTier = "low",
            CliCommand = "agy --model gemini-helium-low",
            TipHu = "Nem érdemes Neon/Carbon High-ot pazarolni triviális lépésekre."
        },
        new()
        {
            TaskTitleHu = "Mindennapi fejlesztés (Ajánlott)",
            ExamplesHu = "Feature építés, több fájlos módosítás, bugfix, tesztírás",
            RecommendedModel = "Orchestrator (Neon)",
            EffortLevel = "Neon High + Helium Med",
            QuotaImpactHu = "Legjobb ár-érték arány",
            QuotaTier = "med",
            CliCommand = "agy --model gemini-pro-orchestrator-neon",
            TipHu = "A csúcsmodell tervez és ellenőriz, a gyors Helium pedig végrehajtja a szerkesztéseket."
        },
        new()
        {
            TaskTitleHu = "Komplex kódolás egy modellben",
            ExamplesHu = "UI/UX iteráció, közepes refaktor, API integráció, kódreview",
            RecommendedModel = "Gemini Neon",
            EffortLevel = "Medium",
            QuotaImpactHu = "Közepes kvótaigény",
            QuotaTier = "med",
            CliCommand = "agy --model gemini-4-neon-medium",
            TipHu = "Napi alapértelmezettnek ideális, ha nem kérsz külön tervező-végrehajtó hand-offot."
        },
        new()
        {
            TaskTitleHu = "Mély tervezés és nehéz hibakeresés",
            ExamplesHu = "Architektúra, több fájlos refaktor, biztonsági audit, rejtett bug",
            RecommendedModel = "Gemini Neon / Carbon",
            EffortLevel = "High",
            QuotaImpactHu = "Magasabb kvótaigény",
            QuotaTier = "high",
            CliCommand = "agy --model gemini-4-neon-high",
            TipHu = "Indulj High-on; ha elkészült a terv, a végrehajtásra válts vissza Medium/Helium-ra."
        },
        new()
        {
            TaskTitleHu = "Extrém, makacs problémák",
            ExamplesHu = "Race condition, nagy migráció, bonyolult matematikai/rendszerhiba",
            RecommendedModel = "Gemini Neon",
            EffortLevel = "Extra (XHigh)",
            QuotaImpactHu = "Nagyon magas kvóta",
            QuotaTier = "max",
            CliCommand = "agy --model gemini-4-neon-xhigh",
            TipHu = "Csak célzottan használd: lassabb és gyorsan fogyasztja az 5 órás és heti keretet."
        }
    ];

    private static async Task<string?> FetchWithEtagAsync(
        string url,
        Dictionary<string, string> etags,
        bool force,
        CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            if (!force && etags.TryGetValue(url, out var existingEtag) && !string.IsNullOrWhiteSpace(existingEtag))
            {
                if (EntityTagHeaderValue.TryParse(existingEtag, out var etagVal))
                    req.Headers.IfNoneMatch.Add(etagVal);
            }

            using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
            if (resp.StatusCode == HttpStatusCode.NotModified)
                return null;

            if (!resp.IsSuccessStatusCode)
                return null;

            if (resp.Headers.ETag is not null)
                etags[url] = resp.Headers.ETag.ToString();

            return await resp.Content.ReadAsStringAsync(ct);
        }
        catch
        {
            return null;
        }
    }

    internal static void ParseReleasesJson(string json, ReleaseInfo info)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("contentHash", out var ch) && ch.ValueKind == JsonValueKind.String)
                info.ContentHash = ch.GetString() ?? "";

            if (root.TryGetProperty("latest", out var latest))
            {
                if (latest.TryGetProperty("models", out var m))
                {
                    info.LatestModelVersion = GetStr(m, "version");
                    info.LatestModelDate = GetStr(m, "date");
                    var u = GetStr(m, "url");
                    if (!string.IsNullOrWhiteSpace(u))
                        info.LatestModelUrl = ToFullUrl(u);
                }
                if (latest.TryGetProperty("hub", out var h))
                    info.LatestHubVersion = GetStr(h, "version");
                if (latest.TryGetProperty("cli", out var c))
                    info.LatestCliVersion = GetStr(c, "version");
            }

            if (root.TryGetProperty("releases", out var rels) && rels.ValueKind == JsonValueKind.Array)
            {
                foreach (var r in rels.EnumerateArray())
                {
                    if (r.TryGetProperty("isModelLaunch", out var isLaunch) && isLaunch.ValueKind == JsonValueKind.True)
                    {
                        info.LatestModelVersion = GetStr(r, "description").Length > 0
                            ? GetStr(r, "description")
                            : GetStr(r, "version");
                        info.LatestModelDate = GetStr(r, "date");
                        info.LatestModelSummary = GetStr(r, "summary");
                        var link = GetStr(r, "link");
                        if (string.IsNullOrWhiteSpace(link)) link = GetStr(r, "url");
                        if (!string.IsNullOrWhiteSpace(link))
                            info.LatestModelUrl = ToFullUrl(link);
                        break;
                    }
                }
            }
        }
        catch { }
    }

    internal static List<ModelCatalogItem> BuildModelCatalog(string? modelsMd, ReleaseInfo releases, UsageSnapshot usage)
    {
        var items = new Dictionary<string, ModelCatalogItem>(StringComparer.OrdinalIgnoreCase);

        // 1. Parse live table from models.md if fetched
        if (!string.IsNullOrWhiteSpace(modelsMd))
        {
            ParseModelsMarkdownTable(modelsMd, items);
            ParseModelsMarkdownDetails(modelsMd, items);
        }

        // 2. Ensure core known families exist even offline/first boot
        string[] coreFallback =
        [
            "Gemini Neon",
            "Gemini Carbon",
            "Gemini Helium",
            "Gemini Hydrogen",
            "Orchestrator",
            "Claude Sonnet 5.5 (thinking)",
            "Claude Opus 5.5 (thinking)"
        ];
        foreach (var name in coreFallback)
        {
            if (!items.ContainsKey(name))
            {
                items[name] = new ModelCatalogItem { Name = name };
            }
        }

        // 3. Discover any brand-new model reported by live `agy models` not yet in table
        foreach (var agyModel in usage.AvailableModels)
        {
            var family = StripEffortSuffix(agyModel.DisplayName);
            if (family.StartsWith("Orchestrator (", StringComparison.OrdinalIgnoreCase))
                family = "Orchestrator";

            bool alreadyPresent = items.Keys.Any(k =>
                k.Equals(family, StringComparison.OrdinalIgnoreCase) ||
                k.Replace("(thinking)", "", StringComparison.OrdinalIgnoreCase).Trim()
                    .Equals(family.Replace("(thinking)", "", StringComparison.OrdinalIgnoreCase).Trim(),
                        StringComparison.OrdinalIgnoreCase));

            if (!alreadyPresent)
            {
                items[family] = new ModelCatalogItem
                {
                    Name = family,
                    IsUnlockedOnAccount = true,
                    SummaryHu = "Új modell a fiókod élő `agy models` listájából.",
                    WhenToUseHu = "Kísérleti vagy újonnan megjelent modell – teszteld a dokumentáció alapján."
                };
            }
        }

        // 4. Enrich metadata + Hungarian guidance + live account unlock flags
        foreach (var item in items.Values)
        {
            EnrichModelGuidance(item, releases);
            ApplyAccountUnlock(item, usage.AvailableModels);
        }

        var result = items.Values.ToList();
        SortCatalog(result);
        return result;
    }

    private static void ParseModelsMarkdownTable(string md, Dictionary<string, ModelCatalogItem> items)
    {
        var lines = md.Split(['\r', '\n']);
        bool inReasoningSection = false;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("## Reasoning model", StringComparison.OrdinalIgnoreCase))
            {
                inReasoningSection = true;
                continue;
            }
            if (inReasoningSection && trimmed.StartsWith("## ", StringComparison.OrdinalIgnoreCase))
                break;

            if (!inReasoningSection || !trimmed.StartsWith('|')) continue;
            if (trimmed.Contains("---") || trimmed.Contains("| Model |", StringComparison.OrdinalIgnoreCase)) continue;

            var cols = trimmed.Split('|', StringSplitOptions.TrimEntries);
            if (cols.Length < 6) continue;

            // cols[0] is empty before leading pipe
            var rawModelCol = cols[1];
            var freeCol = cols[2];
            var proCol = cols[3];
            var ultraCol = cols[4];
            var entCol = cols[5];

            // Strip markdown images: ![](...)
            var cleaned = MarkdownImageRegex().Replace(rawModelCol, "").Trim();
            string url = "https://antigravity.google/docs/models";
            var linkMatch = MarkdownLinkRegex().Match(cleaned);
            if (linkMatch.Success)
            {
                cleaned = linkMatch.Groups[1].Value.Trim();
                url = ToFullUrl(linkMatch.Groups[2].Value.Trim());
            }
            cleaned = cleaned.Replace(@"\*", "*").TrimEnd('*').Trim();
            if (string.IsNullOrWhiteSpace(cleaned)) continue;

            var availabilityParts = new List<string>();
            if (freeCol.Contains('✅')) availabilityParts.Add("Free/Plus");
            if (proCol.Contains('✅')) availabilityParts.Add(proCol.Contains('†') || proCol.Contains("**") ? "Pro (fizetős)" : "Pro");
            if (ultraCol.Contains('✅')) availabilityParts.Add("Ultra");
            if (entCol.Contains('✅') && availabilityParts.Count == 0) availabilityParts.Add("Enterprise");

            var provider = cleaned.Contains("Claude", StringComparison.OrdinalIgnoreCase)
                ? "Anthropic"
                : cleaned.Contains("Orchestrator", StringComparison.OrdinalIgnoreCase)
                    ? "Google (Pár)"
                    : "Google";

            items[cleaned] = new ModelCatalogItem
            {
                Name = cleaned,
                Provider = provider,
                DocsUrl = url,
                PlanAvailability = availabilityParts.Count > 0 ? string.Join(" · ", availabilityParts) : "Korlátozott"
            };
        }
    }

    private static void ParseModelsMarkdownDetails(string md, Dictionary<string, ModelCatalogItem> items)
    {
        foreach (var item in items.Values)
        {
            var heading = "### " + item.Name;
            int idx = md.IndexOf(heading, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) continue;

            int nextSection = md.IndexOf("\n## ", idx + heading.Length, StringComparison.Ordinal);
            if (nextSection < 0) nextSection = Math.Min(md.Length, idx + 1500);
            int nextSub = md.IndexOf("\n### ", idx + heading.Length, StringComparison.Ordinal);
            if (nextSub > 0 && nextSub < nextSection) nextSection = nextSub;

            var block = md[idx..nextSection];
            var ctxMatch = ContextWindowRegex().Match(block);
            if (ctxMatch.Success)
                item.ContextWindow = ctxMatch.Groups[1].Value.Trim();

            var tlMatch = ThinkingLevelsRegex().Match(block);
            if (tlMatch.Success)
            {
                var raw = tlMatch.Groups[1].Value;
                var found = new List<string>();
                foreach (var lvl in new[] { "Minimal", "Low", "Medium", "High", "Extra", "Max" })
                {
                    if (raw.Contains(lvl, StringComparison.OrdinalIgnoreCase))
                        found.Add(lvl == "Extra" ? "XHigh" : lvl);
                }
                if (found.Count > 0)
                    item.AvailableEfforts = found;
            }
        }
    }

    private static void EnrichModelGuidance(ModelCatalogItem item, ReleaseInfo releases)
    {
        var n = item.Name.ToLowerInvariant();

        if (!string.IsNullOrWhiteSpace(releases.LatestModelVersion) &&
            (n.Contains(releases.LatestModelVersion.ToLowerInvariant()) ||
             releases.LatestModelVersion.Contains(item.Name, StringComparison.OrdinalIgnoreCase)))
        {
            item.IsNewLaunch = true;
            item.LaunchDate = releases.LatestModelDate;
        }

        if (n.Contains("neon"))
        {
            item.Provider = "Google";
            item.SpeedLabel = "Közepes";
            item.RoleLabel = "Planner / Napi főmodell";
            item.DefaultEffort = "Medium";
            if (item.AvailableEfforts.Count == 0) item.AvailableEfforts = ["Low", "Medium", "High", "XHigh"];
            if (string.IsNullOrEmpty(item.ContextWindow)) item.ContextWindow = "512K token";
            if (string.IsNullOrEmpty(item.PlanAvailability)) item.PlanAvailability = "Pro (fizetős) · Ultra";
            item.SummaryHu = "A legjobb egyensúly sebesség és mély gondolkodás között; ez a fő mindennapi modell.";
            item.WhenToUseHu = "Komplex kódolás, többlépéses tervezés, nehezebb hibakeresés, kódreview.";
            item.RecommendedEffortHu = "Medium alapért., High tervezéshez, XHigh csak makacs bugokhoz.";
            item.CliSampleId = "gemini-4-neon-medium";
        }
        else if (n.Contains("carbon"))
        {
            item.Provider = "Google";
            item.SpeedLabel = "Alapos (lassabb)";
            item.RoleLabel = "Csak Planner / Mély elemzés";
            item.DefaultEffort = "High";
            if (item.AvailableEfforts.Count == 0) item.AvailableEfforts = ["Low", "Medium", "High"];
            if (string.IsNullOrEmpty(item.ContextWindow)) item.ContextWindow = "512K token";
            if (string.IsNullOrEmpty(item.PlanAvailability)) item.PlanAvailability = "Pro (fizetős) · Ultra";
            item.SummaryHu = "A legmélyebb frontier modell nagy léptékű tervezéshez és hosszú gondolatmenetekhez.";
            item.WhenToUseHu = "Architektúra-tervezés, nagy refaktor, biztonsági és tudományos elemzés.";
            item.RecommendedEffortHu = "High tervezéshez és auditokhoz (ne használd apróságokra).";
            item.CliSampleId = "gemini-4-carbon-high";
        }
        else if (n.Contains("helium"))
        {
            item.Provider = "Google";
            item.SpeedLabel = "Nagyon gyors";
            item.RoleLabel = "Executor / Alapért. Free";
            item.DefaultEffort = "High";
            if (item.AvailableEfforts.Count == 0) item.AvailableEfforts = ["Low", "Medium", "High", "XHigh"];
            if (string.IsNullOrEmpty(item.ContextWindow)) item.ContextWindow = "512K token";
            if (string.IsNullOrEmpty(item.PlanAvailability)) item.PlanAvailability = "Free/Plus · Pro · Ultra";
            item.SummaryHu = "Gyors, takarékos modell fókuszált végrehajtásra és párhuzamos subagentekre.";
            item.WhenToUseHu = "Fájlszerkesztés, tesztfuttatás, boilerplate, gyors iteráció, /swarm munkák.";
            item.RecommendedEffortHu = "Low/Medium apróságokra, High alapértelmezett végrehajtásra.";
            item.CliSampleId = "gemini-helium-medium";
            if (string.IsNullOrEmpty(releases.LatestModelVersion)) item.IsNewLaunch = false;
        }
        else if (n.Contains("hydrogen"))
        {
            item.Provider = "Google";
            item.SpeedLabel = "Gyors";
            item.RoleLabel = "Executor (fallback)";
            item.DefaultEffort = "Medium";
            if (item.AvailableEfforts.Count == 0) item.AvailableEfforts = ["Low", "Medium", "High", "XHigh"];
            if (string.IsNullOrEmpty(item.PlanAvailability)) item.PlanAvailability = "Free/Plus · Pro · Ultra";
            item.SummaryHu = "Minden csomagban elérhető, gyors mindennapi kódoló modell.";
            item.WhenToUseHu = "Csomagfrissítés, dokumentáció, egyszerű UI változtatások, rutin scriptek.";
            item.RecommendedEffortHu = "Low vagy Medium a leggyorsabb, legolcsóbb munkához.";
            item.CliSampleId = "gemini-4-hydrogen-medium";
        }
        else if (n.Contains("orchestrator"))
        {
            item.Provider = "Google (Pár)";
            item.SpeedLabel = "Gyors + Okos";
            item.RoleLabel = "Ajánlott alapértelmezett";
            item.DefaultEffort = "Neon + Helium";
            if (item.AvailableEfforts.Count == 0) item.AvailableEfforts = ["Neon", "Carbon"];
            if (string.IsNullOrEmpty(item.PlanAvailability)) item.PlanAvailability = "Pro (fizetős) · Ultra";
            item.SummaryHu = "Egy beszélgetésben ötvözi a tervező csúcsmodellt a gyors végrehajtóval.";
            item.WhenToUseHu = "Napi fejlesztéshez a legjobb: tervez Neon/Carbon-nal, kódol Helium-mal.";
            item.RecommendedEffortHu = "Planner: Neon/Carbon High • Executor: Helium Medium.";
            item.CliSampleId = "gemini-pro-orchestrator-neon";
        }
        else if (n.Contains("claude opus"))
        {
            item.Provider = "Anthropic";
            item.SpeedLabel = "Alapos";
            item.RoleLabel = "Partner Planner";
            item.DefaultEffort = "Medium";
            if (item.AvailableEfforts.Count == 0) item.AvailableEfforts = ["Low", "Medium", "High"];
            if (string.IsNullOrEmpty(item.PlanAvailability)) item.PlanAvailability = "Pro (fizetős) · Ultra";
            item.SummaryHu = "Anthropic csúcsmodell külön 3rd-party kvótacsoportban (nem fogyasztja a Gemini keretet).";
            item.WhenToUseHu = "Második vélemény, architektúra-ellenőrzés, összetett kódolás.";
            item.RecommendedEffortHu = "Medium napi munkához, High nehéz tervezéshez.";
            item.CliSampleId = "claude-opus-5-5-medium";
        }
        else if (n.Contains("claude sonnet"))
        {
            item.Provider = "Anthropic";
            item.SpeedLabel = "Gyors–Közepes";
            item.RoleLabel = "Partner Executor";
            item.DefaultEffort = "Medium";
            if (item.AvailableEfforts.Count == 0) item.AvailableEfforts = ["Low", "Medium", "High"];
            if (string.IsNullOrEmpty(item.PlanAvailability)) item.PlanAvailability = "Pro (fizetős) · Ultra";
            item.SummaryHu = "Gyors, jó kódminőségű partner modell a külön 3rd-party kvótakeretből.";
            item.WhenToUseHu = "Frontend finomítás, PR review, alternatív kódstílus.";
            item.RecommendedEffortHu = "Medium a legjobb sebesség/minőség arányhoz.";
            item.CliSampleId = "claude-sonnet-5-5-medium";
        }
        else
        {
            if (string.IsNullOrEmpty(item.RoleLabel))
                item.RoleLabel = item.PlanAvailability.Contains("Enterprise") && !item.PlanAvailability.Contains("Pro")
                    ? "Csak Enterprise"
                    : "Kiegészítő modell";
            if (string.IsNullOrEmpty(item.SummaryHu))
                item.SummaryHu = "Hivatalos Antigravity modell a katalógusból.";
            if (string.IsNullOrEmpty(item.WhenToUseHu))
                item.WhenToUseHu = "Részletekért nyisd meg a hivatalos dokumentációt.";
        }
    }

    private static void ApplyAccountUnlock(ModelCatalogItem item, List<AgyModelEntry> availableModels)
    {
        if (availableModels.Count == 0)
        {
            item.IsUnlockedOnAccount = item.PlanAvailability.Contains("Free") || item.PlanAvailability.Contains("Pro");
            return;
        }

        var baseName = item.Name.Replace("(thinking)", "", StringComparison.OrdinalIgnoreCase).Trim();
        var matching = availableModels
            .Where(m => m.DisplayName.Contains(baseName, StringComparison.OrdinalIgnoreCase) ||
                        (baseName.Equals("Orchestrator", StringComparison.OrdinalIgnoreCase) &&
                         m.Id.Contains("orchestrator", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        item.IsUnlockedOnAccount = matching.Count > 0;
        if (matching.Count > 0)
        {
            // Keep sample CLI ID aligned with a real ID on the account
            var preferred = matching.FirstOrDefault(m => m.Id.EndsWith("-medium", StringComparison.OrdinalIgnoreCase))
                            ?? matching.FirstOrDefault(m => m.Id.Contains("neon", StringComparison.OrdinalIgnoreCase))
                            ?? matching[0];
            item.CliSampleId = preferred.Id;

            var parsedEfforts = new List<string>();
            foreach (var m in matching)
            {
                var paren = ParenEffortRegex().Match(m.DisplayName);
                if (paren.Success)
                {
                    var eff = paren.Groups[1].Value.Trim();
                    if (!parsedEfforts.Contains(eff, StringComparer.OrdinalIgnoreCase))
                        parsedEfforts.Add(eff);
                }
            }
            if (parsedEfforts.Count > 0)
                item.AvailableEfforts = parsedEfforts;
        }
    }

    private static void SortCatalog(List<ModelCatalogItem> list)
    {
        int Rank(ModelCatalogItem m)
        {
            if (m.Name.Contains("Orchestrator", StringComparison.OrdinalIgnoreCase)) return 0;
            if (m.Name.Contains("Neon", StringComparison.OrdinalIgnoreCase)) return 1;
            if (m.Name.Contains("Carbon", StringComparison.OrdinalIgnoreCase)) return 2;
            if (m.Name.Contains("Helium", StringComparison.OrdinalIgnoreCase)) return 3;
            if (m.Name.Contains("Hydrogen", StringComparison.OrdinalIgnoreCase)) return 4;
            if (m.Name.Contains("Claude Opus", StringComparison.OrdinalIgnoreCase)) return 5;
            if (m.Name.Contains("Claude Sonnet", StringComparison.OrdinalIgnoreCase)) return 6;
            return m.IsUnlockedOnAccount ? 7 : 20;
        }

        list.Sort((a, b) =>
        {
            int cmp = b.IsUnlockedOnAccount.CompareTo(a.IsUnlockedOnAccount);
            if (cmp != 0) return cmp;
            cmp = Rank(a).CompareTo(Rank(b));
            if (cmp != 0) return cmp;
            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });
    }

    internal static List<PlanInfo> BuildPlans(string? plansMd)
    {
        bool hasByok = plansMd?.Contains("Bring your own Gemini API key", StringComparison.OrdinalIgnoreCase) ?? true;
        bool hasOverage = plansMd?.Contains("AI credit overages", StringComparison.OrdinalIgnoreCase) ?? true;

        var proHighlights = new List<string>
        {
            "Gemini Neon, Carbon, Helium, Hydrogen + Orchestrator",
            "Claude Opus 5.5 és Sonnet 5.5 (fizetős, nem trial)",
            hasOverage ? "Opcionális Google One AI Credit túllépés" : "AI Credit támogatás"
        };

        if (hasByok)
            proHighlights.Add("Saját Gemini API kulcs (BYOK) támogatás");

        return
        [
            new()
            {
                Name = "Free",
                PriceUsd = "$0 / hó",
                QuotaCycleHu = "Heti frissítés",
                HighlightsHu =
                [
                    "Alap kvóta Gemini Helium és Hydrogen modellekre",
                    "Korlátlan Tab kiegészítés, App / CLI / IDE bővítmények"
                ]
            },
            new()
            {
                Name = "Google AI Plus",
                PriceUsd = "$4.99 / hó",
                QuotaCycleHu = "Heti frissítés",
                HighlightsHu =
                [
                    "Nagyobb heti keret belépő szinten",
                    "Gemini Helium és Hydrogen + Google One tárhely"
                ]
            },
            new()
            {
                Name = "Google AI Pro",
                PriceUsd = "$19.99 / hó",
                QuotaCycleHu = "5 órás + heti plafon",
                HighlightsHu = proHighlights,
                IsHighlighted = true
            },
            new()
            {
                Name = "Google AI Ultra (5×)",
                PriceUsd = "$99.99 / hó",
                QuotaCycleHu = "5 órás + magas heti plafon",
                HighlightsHu =
                [
                    "~5× kvótakeret a Pro csomaghoz képest",
                    "Teljes hozzáférés minden Gemini és partner modellhez"
                ]
            },
            new()
            {
                Name = "Google AI Ultra (20×)",
                PriceUsd = "$199.99 / hó",
                QuotaCycleHu = "5 órás + maximális heti plafon",
                HighlightsHu =
                [
                    "~20× kvótakeret intenzív, egész napos agent munkához",
                    "Kiemelt kapacitás és AI Credit túllépés"
                ]
            }
        ];
    }

    internal readonly record struct OpenRouterPriceInfo(
        string Id,
        double InputPer1M,
        double OutputPer1M,
        double? CacheReadPer1M);

    private static async Task<Dictionary<string, OpenRouterPriceInfo>?> FetchOpenRouterPricingAsync(
        Dictionary<string, string> etags,
        bool force,
        CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, OpenRouterModelsUrl);
            if (!force && etags.TryGetValue(OpenRouterModelsUrl, out var existingEtag) && !string.IsNullOrWhiteSpace(existingEtag))
            {
                if (EntityTagHeaderValue.TryParse(existingEtag, out var etagVal))
                    req.Headers.IfNoneMatch.Add(etagVal);
            }

            using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (resp.StatusCode == HttpStatusCode.NotModified || !resp.IsSuccessStatusCode)
                return null;

            if (resp.Headers.ETag is not null)
                etags[OpenRouterModelsUrl] = resp.Headers.ETag.ToString();

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                return null;

            var dict = new Dictionary<string, OpenRouterPriceInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var el in data.EnumerateArray())
            {
                var id = GetStr(el, "id");
                if (string.IsNullOrWhiteSpace(id) || id.StartsWith('~') || id.Contains(":batch", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!id.StartsWith("google/", StringComparison.OrdinalIgnoreCase) &&
                    !id.StartsWith("anthropic/", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!el.TryGetProperty("pricing", out var pricing) || pricing.ValueKind != JsonValueKind.Object)
                    continue;

                if (!TryParsePerMillion(pricing, "prompt", out double inputPer1M) ||
                    !TryParsePerMillion(pricing, "completion", out double outputPer1M))
                    continue;

                double? cachePer1M = TryParsePerMillion(pricing, "input_cache_read", out double cVal) ? cVal : null;
                dict[id] = new OpenRouterPriceInfo(id, inputPer1M, outputPer1M, cachePer1M);
            }

            return dict.Count > 0 ? dict : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool TryParsePerMillion(JsonElement pricingObj, string propName, out double perMillion)
    {
        perMillion = 0;
        if (!pricingObj.TryGetProperty(propName, out var el)) return false;

        string? raw = el.ValueKind switch
        {
            JsonValueKind.String => el.GetString(),
            JsonValueKind.Number => el.GetRawText(),
            _ => null
        };
        if (string.IsNullOrWhiteSpace(raw)) return false;

        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double perToken) && perToken >= 0)
        {
            perMillion = Math.Round(perToken * 1_000_000.0, 4);
            return true;
        }
        return false;
    }

    internal static void ApplyModelPricing(
        List<ModelCatalogItem> catalog,
        Dictionary<string, OpenRouterPriceInfo>? livePrices)
    {
        // Step 1: assign live prices (or keep existing cached live prices, else verified fallback baseline)
        foreach (var item in catalog)
        {
            var n = item.Name.ToLowerInvariant();
            if (n.Contains("orchestrator")) continue; // computed weighted below

            string? orId = MapToOpenRouterId(n);
            OpenRouterPriceInfo? matched = null;

            if (livePrices is { Count: > 0 })
            {
                if (orId is not null && livePrices.TryGetValue(orId, out var direct))
                {
                    matched = direct;
                }
                else
                {
                    var normalized = n.Replace("(thinking)", "").Replace(" ", "-").Trim();
                    var fuzzy = livePrices.Values.FirstOrDefault(p =>
                        p.Id.Contains(normalized, StringComparison.OrdinalIgnoreCase));
                    if (!string.IsNullOrEmpty(fuzzy.Id))
                        matched = fuzzy;
                }
            }

            if (matched.HasValue)
            {
                item.InputPricePer1M = matched.Value.InputPer1M;
                item.OutputPricePer1M = matched.Value.OutputPer1M;
                item.CacheReadPricePer1M = matched.Value.CacheReadPer1M;
                item.IsLivePriced = true;
            }
            else if (!item.IsLivePriced)
            {
                ApplyFallbackBaselinePricing(item, n);
            }

            if (string.IsNullOrWhiteSpace(item.ThroughputLabel))
                item.ThroughputLabel = GetDefaultThroughput(n);
        }

        // Step 2: Orchestrator weighted live estimate (~25% Neon planner + ~75% Helium executor)
        var orch = catalog.FirstOrDefault(c => c.Name.Contains("orchestrator", StringComparison.OrdinalIgnoreCase));
        if (orch is not null)
        {
            var neon = catalog.FirstOrDefault(c => c.Name.Contains("neon", StringComparison.OrdinalIgnoreCase));
            var helium = catalog.FirstOrDefault(c => c.Name.Contains("helium", StringComparison.OrdinalIgnoreCase));

            double nIn = neon?.InputPricePer1M ?? 3.00;
            double nOut = neon?.OutputPricePer1M ?? 15.00;
            double nCache = neon?.CacheReadPricePer1M ?? 0.15;
            double hIn = helium?.InputPricePer1M ?? 1.50;
            double hOut = helium?.OutputPricePer1M ?? 7.50;
            double hCache = helium?.CacheReadPricePer1M ?? 0.075;

            orch.InputPricePer1M = Math.Round(0.25 * nIn + 0.75 * hIn, 4);
            orch.OutputPricePer1M = Math.Round(0.25 * nOut + 0.75 * hOut, 4);
            orch.CacheReadPricePer1M = Math.Round(0.25 * nCache + 0.75 * hCache, 4);
            orch.IsLivePriced = (neon?.IsLivePriced ?? false) && (helium?.IsLivePriced ?? false);
            orch.ThroughputLabel = "~190 tok/s";
        }

        // Step 3: blended (3:1 input:output) + typical task estimate
        foreach (var item in catalog)
        {
            if (!item.InputPricePer1M.HasValue || !item.OutputPricePer1M.HasValue) continue;
            double inp = item.InputPricePer1M.Value;
            double outp = item.OutputPricePer1M.Value;
            double cache = item.CacheReadPricePer1M ?? (inp * 0.05);

            item.BlendedPricePer1M = Math.Round((3.0 * inp + outp) / 4.0, 4);

            // Representative agent turn: 60K cache read + 10K fresh input + 6K output/thinking = 76K tokens
            double taskCost = (60_000.0 * cache + 10_000.0 * inp + 6_000.0 * outp) / 1_000_000.0;
            item.TypicalTaskEstimateHu = string.Format(
                CultureInfo.InvariantCulture,
                "Tipikus feladat: ~76K tok ≈ ${0:0.00}",
                taskCost);
        }

        // Step 4: relative quota burn multiplier vs Helium baseline (or minimum unlocked blended > 0)
        var heliumBase = catalog.FirstOrDefault(c => c.Name.Contains("helium", StringComparison.OrdinalIgnoreCase))?.BlendedPricePer1M;
        double baseline = heliumBase is > 0
            ? heliumBase.Value
            : catalog.Where(c => c.IsUnlockedOnAccount && c.BlendedPricePer1M is > 0)
                     .Select(c => c.BlendedPricePer1M!.Value)
                     .DefaultIfEmpty(3.0)
                     .Min();

        foreach (var item in catalog)
        {
            if (item.BlendedPricePer1M is > 0 && baseline > 0)
                item.RelativeQuotaMultiplier = Math.Round(item.BlendedPricePer1M.Value / baseline, 2);
        }
    }

    private static string? MapToOpenRouterId(string lowerName)
    {
        if (lowerName.Contains("helium")) return "google/gemini-helium";
        if (lowerName.Contains("hydrogen")) return "google/gemini-4-hydrogen";
        if (lowerName.Contains("neon")) return "google/gemini-4-neon";
        if (lowerName.Contains("carbon")) return "google/gemini-4-carbon";
        if (lowerName.Contains("argon")) return "google/gemini-4-argon";
        if (lowerName.Contains("claude opus 5.5")) return "anthropic/claude-opus-5.5";
        if (lowerName.Contains("claude sonnet 5.5")) return "anthropic/claude-sonnet-5.5";
        if (lowerName.Contains("3.1 pro")) return "google/gemini-3.1-pro-preview";
        return null;
    }

    private static void ApplyFallbackBaselinePricing(ModelCatalogItem item, string lowerName)
    {
        if (lowerName.Contains("helium") || lowerName.Contains("hydrogen"))
        {
            item.InputPricePer1M = 1.50;
            item.OutputPricePer1M = 7.50;
            item.CacheReadPricePer1M = 0.075;
        }
        else if (lowerName.Contains("claude sonnet 5.5"))
        {
            item.InputPricePer1M = 2.00;
            item.OutputPricePer1M = 10.00;
            item.CacheReadPricePer1M = 0.10;
        }
        else if (lowerName.Contains("neon"))
        {
            item.InputPricePer1M = 3.00;
            item.OutputPricePer1M = 15.00;
            item.CacheReadPricePer1M = 0.15;
        }
        else if (lowerName.Contains("carbon") || lowerName.Contains("argon") || lowerName.Contains("claude opus 5.5"))
        {
            item.InputPricePer1M = 4.00;
            item.OutputPricePer1M = 20.00;
            item.CacheReadPricePer1M = 0.20;
        }
    }

    private static string GetDefaultThroughput(string lowerName)
    {
        if (lowerName.Contains("helium")) return "~240 tok/s";
        if (lowerName.Contains("hydrogen")) return "~190 tok/s";
        if (lowerName.Contains("neon")) return "~125 tok/s";
        if (lowerName.Contains("claude sonnet")) return "~110 tok/s";
        if (lowerName.Contains("carbon") || lowerName.Contains("argon")) return "~88 tok/s";
        if (lowerName.Contains("claude opus")) return "~85 tok/s";
        return "";
    }

    private static string StripEffortSuffix(string displayName)
    {
        return ParenEffortRegex().Replace(displayName, "").Trim();
    }

    private static string ToFullUrl(string pathOrUrl)
    {
        var trimmed = pathOrUrl.Trim();
        if (trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return trimmed;
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            return "https://" + trimmed["http://".Length..];
        if (!trimmed.StartsWith('/')) trimmed = "/" + trimmed;
        return "https://antigravity.google" + trimmed;
    }

    private static string GetStr(JsonElement obj, string prop)
    {
        if (obj.TryGetProperty(prop, out var el) && el.ValueKind == JsonValueKind.String)
            return el.GetString() ?? "";
        return "";
    }

    [GeneratedRegex(@"!\[[^\]]*\]\([^\)]*\)")]
    private static partial Regex MarkdownImageRegex();

    [GeneratedRegex(@"\[([^\]]+)\]\(([^\)]+)\)")]
    private static partial Regex MarkdownLinkRegex();

    [GeneratedRegex(@"\bContext window\*\*?:\s*([^\r\n]+)", RegexOptions.IgnoreCase)]
    private static partial Regex ContextWindowRegex();

    [GeneratedRegex(@"\bThinking levels\*\*?:\s*([^\r\n]+)", RegexOptions.IgnoreCase)]
    private static partial Regex ThinkingLevelsRegex();

    [GeneratedRegex(@"\s*\((Low|Medium|High|XHigh|Extra|Max|Minimal|Neon|Carbon)\)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex ParenEffortRegex();
}
