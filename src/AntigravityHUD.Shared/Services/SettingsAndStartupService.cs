using System.IO;
using System.Text.Json;
using AntigravityHUD.Shared.Analytics;
using AntigravityHUD.Shared.Models;
using Microsoft.Win32;

namespace AntigravityHUD.Shared.Services;

public sealed class SettingsAndStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "AntigravityHUD";
    private const int MaxHistoryPoints = 500;
    private static readonly TimeSpan HistoryRetention = TimeSpan.FromDays(7);
    private static readonly TimeSpan DedupeWindow = TimeSpan.FromMinutes(10);

    public static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string DataDirectory { get; }
    public string SettingsPath { get; }
    public string CachePath { get; }
    public string HistoryPath { get; }

    public SettingsAndStartupService(string? dataDirectoryOverride = null)
    {
        DataDirectory = !string.IsNullOrWhiteSpace(dataDirectoryOverride)
            ? dataDirectoryOverride
            : ResolveSharedDataDirectory();
        Directory.CreateDirectory(DataDirectory);
        SettingsPath = Path.Combine(DataDirectory, "settings.json");
        CachePath = Path.Combine(DataDirectory, "cache.json");
        HistoryPath = Path.Combine(DataDirectory, "history.json");
    }

    public static string ResolveSharedDataDirectory()
    {
        // Bypass MSIX LocalApplicationData virtualization by resolving UserProfile\AppData\Local directly
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            var realLocal = Path.Combine(userProfile, "AppData", "Local", "AntigravityHUD");
            if (Directory.Exists(realLocal) || Directory.Exists(Path.GetDirectoryName(realLocal)))
                return realLocal;
        }
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AntigravityHUD");
    }

    public UserSettings LoadSettings() =>
        ReadJsonOrDefault(SettingsPath, () => new UserSettings());

    public void SaveSettings(UserSettings settings) =>
        AtomicWriteJson(SettingsPath, settings);

    public CachedState LoadCache() =>
        ReadJsonOrDefault(CachePath, () => new CachedState());

    public void SaveCache(CachedState cache) =>
        AtomicWriteJson(CachePath, cache);

    public QuotaHistoryStore LoadHistory() =>
        ReadJsonOrDefault(HistoryPath, () => new QuotaHistoryStore());

    public void SaveHistory(QuotaHistoryStore history) =>
        AtomicWriteJson(HistoryPath, history);

    public QuotaHistoryStore RecordUsageSnapshot(UsageSnapshot usage, DateTimeOffset? nowUtc = null)
    {
        var store = LoadHistory();
        var (g5, gw, c5, cw) = ChartDataBuilder.ExtractSnapshotPercents(usage);
        if (!g5.HasValue && !gw.HasValue && !c5.HasValue && !cw.HasValue)
            return store;

        var ts = usage.FetchedAtUtc == default ? (nowUtc ?? DateTimeOffset.UtcNow) : usage.FetchedAtUtc;
        var referenceNow = nowUtc ?? DateTimeOffset.UtcNow;
        var cutoff = referenceNow - HistoryRetention;

        // Prune expired points
        store.Points.RemoveAll(p => p.TimestampUtc < cutoff);
        store.Points.Sort((a, b) => a.TimestampUtc.CompareTo(b.TimestampUtc));

        var last = store.Points.LastOrDefault();
        if (last is not null &&
            (ts - last.TimestampUtc) < DedupeWindow &&
            (ts - last.TimestampUtc) >= TimeSpan.Zero &&
            last.Gemini5hPercent == g5 &&
            last.GeminiWeeklyPercent == gw &&
            last.Claude5hPercent == c5 &&
            last.ClaudeWeeklyPercent == cw)
        {
            last.TimestampUtc = ts;
            last.RemainingCredits = usage.RemainingCredits ?? last.RemainingCredits;
        }
        else
        {
            store.Points.Add(new QuotaHistoryPoint
            {
                TimestampUtc = ts,
                Gemini5hPercent = g5,
                GeminiWeeklyPercent = gw,
                Claude5hPercent = c5,
                ClaudeWeeklyPercent = cw,
                RemainingCredits = usage.RemainingCredits
            });
        }

        // Cap at MaxHistoryPoints keeping most recent
        if (store.Points.Count > MaxHistoryPoints)
        {
            int removeCount = store.Points.Count - MaxHistoryPoints;
            store.Points.RemoveRange(0, removeCount);
        }

        SaveHistory(store);
        return store;
    }

    public bool IsStartupEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var val = key?.GetValue(RunValueName) as string;
            return !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public bool SetStartupEnabled(bool enabled, string? trayExePathOverride = null)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (key is null) return false;

            if (enabled)
            {
                var exePath = !string.IsNullOrWhiteSpace(trayExePathOverride)
                    ? trayExePathOverride
                    : ResolveTrayExecutablePath();
                if (string.IsNullOrWhiteSpace(exePath)) return false;
                key.SetValue(RunValueName, $"\"{exePath}\" --minimized", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(RunValueName, throwOnMissingValue: false);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string? ResolveTrayExecutablePath()
    {
        var current = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(current) &&
            Path.GetFileName(current).Equals("AntigravityHUD.exe", StringComparison.OrdinalIgnoreCase) &&
            File.Exists(current))
        {
            return current;
        }

        return HudStateCoordinator.FindTrayExecutable() ?? current;
    }

    private static T ReadJsonOrDefault<T>(string path, Func<T> factory) where T : class
    {
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var parsed = JsonSerializer.Deserialize<T>(json, JsonOpts);
                if (parsed is not null) return parsed;
            }
        }
        catch
        {
            // Graceful fallback on corrupt/locked JSON
        }
        return factory();
    }

    private static void AtomicWriteJson<T>(string targetPath, T value)
    {
        var tmp = $"{targetPath}.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp";
        try
        {
            var dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(value, JsonOpts);
            File.WriteAllText(tmp, json);
            File.Move(tmp, targetPath, overwrite: true);
        }
        catch
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        }
    }
}
