using System.IO;
using System.Text.Json;
using AntigravityHUD.Models;
using Microsoft.Win32;

namespace AntigravityHUD.Services;

public sealed class SettingsAndStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "AntigravityHUD";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string DataDirectory { get; }
    public string SettingsPath { get; }
    public string CachePath { get; }

    public SettingsAndStartupService()
    {
        DataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AntigravityHUD");
        Directory.CreateDirectory(DataDirectory);
        SettingsPath = Path.Combine(DataDirectory, "settings.json");
        CachePath = Path.Combine(DataDirectory, "cache.json");
    }

    public UserSettings LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var parsed = JsonSerializer.Deserialize<UserSettings>(json, JsonOpts);
                if (parsed is not null) return parsed;
            }
        }
        catch { }
        return new UserSettings();
    }

    public void SaveSettings(UserSettings settings) => AtomicWriteJson(SettingsPath, settings);

    public CachedState LoadCache()
    {
        try
        {
            if (File.Exists(CachePath))
            {
                var json = File.ReadAllText(CachePath);
                var parsed = JsonSerializer.Deserialize<CachedState>(json, JsonOpts);
                if (parsed is not null) return parsed;
            }
        }
        catch { }
        return new CachedState();
    }

    public void SaveCache(CachedState cache) => AtomicWriteJson(CachePath, cache);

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

    public bool SetStartupEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (key is null) return false;

            if (enabled)
            {
                var exePath = Environment.ProcessPath;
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

    private static void AtomicWriteJson<T>(string targetPath, T value)
    {
        try
        {
            var dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var tmp = targetPath + ".tmp";
            var json = JsonSerializer.Serialize(value, JsonOpts);
            File.WriteAllText(tmp, json);
            File.Move(tmp, targetPath, overwrite: true);
        }
        catch
        {
            // Ignore transient IO failures
        }
    }
}
