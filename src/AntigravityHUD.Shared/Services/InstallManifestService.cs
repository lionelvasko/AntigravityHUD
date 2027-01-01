using System.IO;
using System.Text.Json;
using AntigravityHUD.Shared.Models;
using Microsoft.Win32;

namespace AntigravityHUD.Shared.Services;

public static class InstallManifestService
{
    public const string UninstallRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AntigravityHUD";
    public const string ManifestFileName = "install-manifest.json";
    public const string SetupExeName = "AntigravityHUD-Setup.exe";
    public const string UninstallExeName = "Uninstall.exe";
    public const string WidgetPackageName = "LionelVasko.AntigravityHUD.Widget";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string GetDefaultInstallDirectory()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "Programs", "AntigravityHUD");
    }

    public static string? GetInstalledDirectory()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(UninstallRegistryPath, writable: false);
            var installLoc = key?.GetValue("InstallLocation") as string;
            if (!string.IsNullOrWhiteSpace(installLoc) &&
                File.Exists(Path.Combine(installLoc, ManifestFileName)))
            {
                return installLoc;
            }
        }
        catch { }

        var defaultDir = GetDefaultInstallDirectory();
        if (File.Exists(Path.Combine(defaultDir, ManifestFileName)))
            return defaultDir;

        return null;
    }

    public static InstallManifest? LoadManifest(string installDirectory)
    {
        if (string.IsNullOrWhiteSpace(installDirectory)) return null;
        try
        {
            var path = Path.Combine(installDirectory, ManifestFileName);
            if (!File.Exists(path)) return null;
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<InstallManifest>(json, JsonOpts);
        }
        catch
        {
            return null;
        }
    }

    public static void SaveManifest(string installDirectory, InstallManifest manifest)
    {
        Directory.CreateDirectory(installDirectory);
        var path = Path.Combine(installDirectory, ManifestFileName);
        var tmp = $"{path}.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp";
        try
        {
            var json = JsonSerializer.Serialize(manifest, JsonOpts);
            File.WriteAllText(tmp, json);
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            throw;
        }
    }

    public static FeatureDiff ComputeFeatureDiff(HudFeature existing, HudFeature desired) => new(
        ToInstall: desired & ~existing,
        ToRemove: existing & ~desired,
        ToKeep: existing & desired);

    public static string? FindInstalledSetupExe()
    {
        var dir = GetInstalledDirectory();
        if (string.IsNullOrWhiteSpace(dir)) return null;
        var exe = Path.Combine(dir, SetupExeName);
        return File.Exists(exe) ? exe : null;
    }

    public static HudFeature ParseFeaturesArg(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return HudFeature.None;
        var result = HudFeature.None;
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (part.Equals("all", StringComparison.OrdinalIgnoreCase)) return HudFeature.All;
            if (part.Equals("tray", StringComparison.OrdinalIgnoreCase)) result |= HudFeature.Tray;
            if (part.Equals("desktop", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("winui3", StringComparison.OrdinalIgnoreCase)) result |= HudFeature.Desktop;
            if (part.Equals("widget", StringComparison.OrdinalIgnoreCase)) result |= HudFeature.Widget;
        }
        return result;
    }

    public static string FormatFeaturesArg(HudFeature features)
    {
        var parts = new List<string>();
        if (features.HasFlag(HudFeature.Tray)) parts.Add("tray");
        if (features.HasFlag(HudFeature.Desktop)) parts.Add("desktop");
        if (features.HasFlag(HudFeature.Widget)) parts.Add("widget");
        return string.Join(",", parts);
    }
}
