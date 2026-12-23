using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Xunit;

namespace AntigravityHUD.Shared.Tests;

public sealed class DocsSyncServiceTests
{
    [Fact]
    public void ParseReleasesJson_ExtractsLatestModelAndCli()
    {
        const string json = """
            {
              "contentHash": "abc123",
              "latest": {
                "models": { "version": "Gemini Helium", "date": "2026-12-18", "url": "/docs/changelog" },
                "hub": { "version": "2.1.0" },
                "cli": { "version": "1.6.4" }
              },
              "releases": [
                { "isModelLaunch": true, "description": "Gemini Helium", "date": "2026-12-18", "summary": "Fast executor", "link": "/docs/helium" }
              ]
            }
            """;

        var info = new ReleaseInfo();
        DocsSyncService.ParseReleasesJson(json, info);

        Assert.Equal("abc123", info.ContentHash);
        Assert.Equal("1.6.4", info.LatestCliVersion);
        Assert.Equal("Gemini Helium", info.LatestModelVersion);
        Assert.Equal("https://antigravity.google/docs/helium", info.LatestModelUrl);
    }

    [Fact]
    public void BuildModelCatalog_MatchesAccountModelsAndParsesMarkdown()
    {
        const string md = """
            ## Reasoning models
            | Model | Free | Pro | Ultra | Enterprise |
            | --- | --- | --- | --- | --- |
            | [Gemini Neon](/docs/neon) | ❌ | ✅ | ✅ | ✅ |
            | [Gemini Helium](/docs/helium) | ✅ | ✅ | ✅ | ✅ |

            ### Gemini Neon
            **Context window**: 512K tokens
            **Thinking levels**: Low, Medium, High, Extra
            """;

        var usage = new UsageSnapshot
        {
            AvailableModels =
            [
                new AgyModelEntry { Id = "gemini-4-neon-medium", DisplayName = "Gemini Neon (Medium)" },
                new AgyModelEntry { Id = "gemini-helium-low", DisplayName = "Gemini Helium (Low)" }
            ]
        };

        var catalog = DocsSyncService.BuildModelCatalog(md, new ReleaseInfo(), usage);

        var neon = catalog.First(c => c.Name == "Gemini Neon");
        Assert.True(neon.IsUnlockedOnAccount);
        Assert.Equal("gemini-4-neon-medium", neon.CliSampleId);
        Assert.Equal("512K tokens", neon.ContextWindow);

        var carbon = catalog.First(c => c.Name == "Gemini Carbon");
        Assert.False(carbon.IsUnlockedOnAccount);
    }

    [Fact]
    public void ApplyModelPricing_ComputesOrchestratorWeightedAndRelativeMultiplier()
    {
        var catalog = new List<ModelCatalogItem>
        {
            new() { Name = "Gemini Helium", IsUnlockedOnAccount = true },
            new() { Name = "Gemini Neon", IsUnlockedOnAccount = true },
            new() { Name = "Orchestrator", IsUnlockedOnAccount = true }
        };

        var live = new Dictionary<string, DocsSyncService.OpenRouterPriceInfo>(StringComparer.OrdinalIgnoreCase)
        {
            ["google/gemini-helium"] = new("google/gemini-helium", 1.0, 5.0, 0.1),
            ["google/gemini-4-neon"] = new("google/gemini-4-neon", 3.0, 15.0, 0.3)
        };

        DocsSyncService.ApplyModelPricing(catalog, live);

        var helium = catalog.First(c => c.Name == "Gemini Helium");
        var neon = catalog.First(c => c.Name == "Gemini Neon");
        var orch = catalog.First(c => c.Name == "Orchestrator");

        Assert.Equal(2.0, helium.BlendedPricePer1M);
        Assert.Equal(1.0, helium.RelativeQuotaMultiplier);
        Assert.Equal(6.0, neon.BlendedPricePer1M);
        Assert.Equal(3.0, neon.RelativeQuotaMultiplier);
        Assert.Equal(1.5, orch.InputPricePer1M);
        Assert.Equal(7.5, orch.OutputPricePer1M);
        Assert.Equal(3.0, orch.BlendedPricePer1M);
        Assert.Equal(1.5, orch.RelativeQuotaMultiplier);
        Assert.True(orch.IsLivePriced);
    }

    [Fact]
    public void BuildPlans_IncludesProHighlight()
    {
        var plans = DocsSyncService.BuildPlans("Bring your own Gemini API key and AI credit overages");
        Assert.True(plans.Count >= 5);
        Assert.Single(plans, p => p.IsHighlighted && p.Name == "Google AI Pro");
    }
}
