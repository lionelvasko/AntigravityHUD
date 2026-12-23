using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Xunit;

namespace AntigravityHUD.Shared.Tests;

public sealed class AgyCliServiceTests
{
    [Fact]
    public void TryParseUsageJson_ParsesNestedCommandDataGroups()
    {
        const string json = """
            prefix noise before json
            {
              "command": {
                "data": {
                  "groups": [
                    {
                      "name": "Gemini Models",
                      "description": "Models within this group: Neon, Helium",
                      "buckets": [
                        { "id": "g5", "name": "5h", "window": "5h", "remaining_fraction": 0.81, "reset_time": "2026-12-23T12:00:00Z" },
                        { "id": "gw", "name": "weekly", "window": "weekly", "remaining_fraction": 0.45 }
                      ]
                    }
                  ]
                }
              }
            }
            """;

        var groups = new List<QuotaGroup>();
        bool ok = AgyCliService.TryParseUsageJson(json, groups);

        Assert.True(ok);
        Assert.Single(groups);
        Assert.Equal("Gemini Models", groups[0].Name);
        Assert.Equal(2, groups[0].Buckets.Count);
        Assert.Equal(81, groups[0].Buckets[0].RemainingPercent);
        Assert.True(groups[0].Buckets[0].HasActiveReset);
        Assert.Equal(45, groups[0].Buckets[1].RemainingPercent);
        Assert.False(groups[0].Buckets[1].HasActiveReset);
    }

    [Fact]
    public void TryParseUsageJson_ParsesTopLevelGroups()
    {
        const string json = """
            {
              "groups": [
                {
                  "name": "Claude / 3P",
                  "buckets": [
                    { "id": "c5", "window": "5h", "remaining_fraction": 1.0 }
                  ]
                }
              ]
            }
            """;

        var groups = new List<QuotaGroup>();
        Assert.True(AgyCliService.TryParseUsageJson(json, groups));
        Assert.Single(groups);
        Assert.Equal(100, groups[0].Buckets[0].RemainingPercent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("{ \"groups\": [] }")]
    public void TryParseUsageJson_ReturnsFalseOnEmptyOrMalformed(string input)
    {
        var groups = new List<QuotaGroup>();
        Assert.False(AgyCliService.TryParseUsageJson(input, groups));
    }

    [Fact]
    public void TryParseCreditsJson_ParsesCreditsAndUpgradeUri()
    {
        const string json = """
            {
              "command": {
                "data": {
                  "remaining_credits": 125.5,
                  "upgrade_uri": "https://one.google.com/ai/credits"
                }
              }
            }
            """;

        var snap = new UsageSnapshot();
        AgyCliService.TryParseCreditsJson(json, snap);

        Assert.Equal(125.5, snap.RemainingCredits);
        Assert.Equal("https://one.google.com/ai/credits", snap.CreditsUpgradeUri);
    }

    [Fact]
    public void ParseModelsOutput_DeduplicatesAndSkipsInvalidLines()
    {
        const string stdout = """
            invalid line without tab
            gemini-4-neon-medium	Gemini Neon (Medium)
            gemini-4-neon-medium	Duplicate Neon
            gemini-helium-low	Gemini Helium (Low)
            """;

        var snap = new UsageSnapshot();
        AgyCliService.ParseModelsOutput(stdout, snap);

        Assert.Equal(2, snap.AvailableModels.Count);
        Assert.Equal("gemini-4-neon-medium", snap.AvailableModels[0].Id);
        Assert.Equal("Gemini Neon (Medium)", snap.AvailableModels[0].DisplayName);
        Assert.Equal("gemini-helium-low", snap.AvailableModels[1].Id);
    }
}
