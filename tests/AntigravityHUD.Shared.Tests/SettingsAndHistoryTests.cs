using System.IO;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Xunit;

namespace AntigravityHUD.Shared.Tests;

public sealed class SettingsAndHistoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly SettingsAndStartupService _svc;

    public SettingsAndHistoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "AntigravityHUD_Tests_" + Guid.NewGuid().ToString("N"));
        _svc = new SettingsAndStartupService(_tempDir);
    }

    [Fact]
    public void SaveAndLoadSettings_RoundTrips()
    {
        var s = new UserSettings { CompactMode = true, ThemePreference = "Light", RefreshIntervalMinutes = 15 };
        _svc.SaveSettings(s);

        var loaded = _svc.LoadSettings();
        Assert.True(loaded.CompactMode);
        Assert.Equal("Light", loaded.ThemePreference);
        Assert.Equal(15, loaded.RefreshIntervalMinutes);
    }

    [Fact]
    public void CorruptedJson_FallsBackGracefully()
    {
        File.WriteAllText(_svc.SettingsPath, "{ invalid json !!!");
        File.WriteAllText(_svc.CachePath, "not json");
        File.WriteAllText(_svc.HistoryPath, "[broken");

        var settings = _svc.LoadSettings();
        var cache = _svc.LoadCache();
        var history = _svc.LoadHistory();

        Assert.NotNull(settings);
        Assert.NotNull(cache);
        Assert.Empty(history.Points);
    }

    [Fact]
    public void RecordUsageSnapshot_DeduplicatesIdenticalWithinTenMinutes()
    {
        var t0 = new DateTimeOffset(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);
        var u1 = MakeUsage(t0, 0.85, 0.70);
        var u2 = MakeUsage(t0.AddMinutes(5), 0.85, 0.70);
        var u3 = MakeUsage(t0.AddMinutes(6), 0.80, 0.70);

        _svc.RecordUsageSnapshot(u1, t0);
        _svc.RecordUsageSnapshot(u2, t0.AddMinutes(5));
        var store = _svc.RecordUsageSnapshot(u3, t0.AddMinutes(6));

        Assert.Equal(2, store.Points.Count);
        Assert.Equal(85, store.Points[0].Gemini5hPercent);
        Assert.Equal(t0.AddMinutes(5), store.Points[0].TimestampUtc);
        Assert.Equal(80, store.Points[1].Gemini5hPercent);
    }

    [Fact]
    public void RecordUsageSnapshot_PrunesOlderThan7DaysAndCapsAt500()
    {
        var now = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var seed = new QuotaHistoryStore();
        seed.Points.Add(new QuotaHistoryPoint { TimestampUtc = now.AddDays(-8), Gemini5hPercent = 10 });
        for (int i = 0; i < 510; i++)
        {
            seed.Points.Add(new QuotaHistoryPoint
            {
                TimestampUtc = now.AddMinutes(-600 + i),
                Gemini5hPercent = i % 100
            });
        }
        _svc.SaveHistory(seed);

        var updated = _svc.RecordUsageSnapshot(MakeUsage(now, 0.99, 0.90), now);

        Assert.Equal(500, updated.Points.Count);
        Assert.All(updated.Points, p => Assert.True(p.TimestampUtc >= now.AddDays(-7)));
        Assert.Equal(99, updated.Points[^1].Gemini5hPercent);
    }

    private static UsageSnapshot MakeUsage(DateTimeOffset ts, double g5, double gw) => new()
    {
        FetchedAtUtc = ts,
        Groups =
        [
            new QuotaGroup
            {
                Name = "Gemini Models",
                Buckets =
                [
                    new QuotaBucket { Window = "5h", RemainingFraction = g5 },
                    new QuotaBucket { Window = "weekly", RemainingFraction = gw }
                ]
            }
        ]
    };

    public void Dispose()
    {
        try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true); } catch { }
    }
}
