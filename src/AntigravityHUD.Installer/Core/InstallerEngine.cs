using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;
using Microsoft.Win32;

namespace AntigravityHUD.Installer.Core;

internal sealed record InstallOptions(
    string InstallDirectory,
    HudFeature Features,
    bool CreateStartMenuShortcuts = true,
    bool CreateDesktopShortcut = false,
    bool StartWithWindows = true,
    string? PayloadZipPathOverride = null,
    bool SandboxMode = false,
    string? AppVersion = null);

internal sealed record UninstallOptions(
    string InstallDirectory,
    bool DeleteUserData = false,
    bool SandboxMode = false,
    bool ScheduleSelfDelete = false);

internal sealed record InstallResult(
    bool Success,
    string Message,
    List<string> Warnings,
    InstallManifest? Manifest);

internal static class InstallerEngine
{
    public const string EmbeddedPayloadResourceName = "AntigravityHUD.Installer.payload.zip";

    private static readonly string[] ManagedProcessNames =
    [
        "AntigravityHUD",
        "AntigravityHUD.Desktop",
        "AntigravityHUD.WidgetProvider"
    ];

    public static Stream? OpenPayloadStream(string? overridePath = null)
    {
        if (!string.IsNullOrWhiteSpace(overridePath))
            return File.Exists(overridePath) ? File.OpenRead(overridePath) : null;

        var embedded = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedPayloadResourceName);
        if (embedded is not null)
            return embedded;

        var sidecar = Path.Combine(AppContext.BaseDirectory, "Payload", "payload.zip");
        if (File.Exists(sidecar))
            return File.OpenRead(sidecar);

        var sidecarRoot = Path.Combine(AppContext.BaseDirectory, "payload.zip");
        if (File.Exists(sidecarRoot))
            return File.OpenRead(sidecarRoot);

        return null;
    }

    public static bool HasPayloadAvailable(string? overridePath = null)
    {
        using var stream = OpenPayloadStream(overridePath);
        return stream is not null;
    }

    public static async Task<InstallResult> ExecuteInstallOrModifyAsync(
        InstallOptions opts,
        IProgress<(int Percent, string Status)>? progress = null)
    {
        var warnings = new List<string>();

        if (opts.Features == HudFeature.None)
            return new InstallResult(false, "Válassz legalább egy telepítendő komponenst.", warnings, null);

        var installDir = Path.GetFullPath(opts.InstallDirectory);
        var version = string.IsNullOrWhiteSpace(opts.AppVersion)
            ? AppUpdateService.GetCurrentAppVersion()
            : opts.AppVersion;

        try
        {
            progress?.Report((5, "Telepítési terv előkészítése..."));
            var existingManifest = InstallManifestService.LoadManifest(installDir);
            var existingFeatures = existingManifest?.GetFeatures() ?? HudFeature.None;
            var diff = InstallManifestService.ComputeFeatureDiff(existingFeatures, opts.Features);

            if (!opts.SandboxMode)
            {
                progress?.Report((12, "Futó Antigravity HUD folyamatok leállítása..."));
                await StopRunningAppsAsync();
            }

            Directory.CreateDirectory(installDir);

            // 1. Remove unchecked features cleanly
            if (diff.ToRemove != HudFeature.None)
            {
                progress?.Report((24, "Kivett komponensek eltávolítása..."));
                if (diff.ToRemove.HasFlag(HudFeature.Widget))
                {
                    if (!opts.SandboxMode)
                    {
                        var err = await RunWidgetPowerShellAsync("unregister", installDir);
                        if (!string.IsNullOrWhiteSpace(err))
                            warnings.Add($"Widget eltávolítási megjegyzés: {err}");
                    }
                    DeleteDirectoryClean(Path.Combine(installDir, "widget"));
                }
                if (diff.ToRemove.HasFlag(HudFeature.Tray))
                {
                    DeleteDirectoryClean(Path.Combine(installDir, "tray"));
                }
                if (diff.ToRemove.HasFlag(HudFeature.Desktop))
                {
                    DeleteDirectoryClean(Path.Combine(installDir, "desktop"));
                }
            }

            // 2. Extract all selected features fresh so updates never leave stale binaries
            progress?.Report((40, "Kiválasztott komponensek kicsomagolása..."));
            using var payloadStream = OpenPayloadStream(opts.PayloadZipPathOverride);
            if (payloadStream is null)
            {
                return new InstallResult(false, "A telepítőcsomag (payload.zip) nem található ebben a buildben.", warnings, null);
            }

            ExtractSelectedFeatures(payloadStream, installDir, opts.Features, progress);

            // 3. Register Widget if selected
            if (opts.Features.HasFlag(HudFeature.Widget))
            {
                var widgetDir = Path.Combine(installDir, "widget");
                Directory.CreateDirectory(Path.Combine(widgetDir, "Public"));
                if (!opts.SandboxMode)
                {
                    progress?.Report((78, "Windows 11 Widget regisztrálása..."));
                    var widgetErr = await RunWidgetPowerShellAsync("register", installDir);
                    if (!string.IsNullOrWhiteSpace(widgetErr))
                    {
                        warnings.Add(
                            "A Widget fájljai felkerültek, de a Windows 11 regisztrációhoz Developer Mode szükséges " +
                            "(Beállítások → Rendszer → Fejlesztőknek). Utána a telepítő újrafuttatásával aktiválható.");
                    }
                }
            }

            // 4. Copy Setup & Uninstall binaries into install folder
            progress?.Report((86, "Karbantartó és eltávolító fájlok mentése..."));
            CopySelfAsMaintainerAndUninstaller(installDir);

            // 5. Save manifest
            var manifest = new InstallManifest
            {
                Version = version,
                InstallDirectory = installDir,
                CreateStartMenuShortcuts = opts.CreateStartMenuShortcuts,
                CreateDesktopShortcut = opts.CreateDesktopShortcut,
                StartWithWindows = opts.StartWithWindows,
                InstalledAtUtc = existingManifest?.InstalledAtUtc ?? DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            manifest.SetFeatures(opts.Features);
            InstallManifestService.SaveManifest(installDir, manifest);

            // 6. Shortcuts, startup, uninstall registry entry
            if (!opts.SandboxMode)
            {
                progress?.Report((93, "Parancsikonok és Windows-bejegyzés frissítése..."));
                UpdateShortcuts(installDir, manifest, warnings);
                UpdateStartupEntry(installDir, manifest);
                RegisterUninstallEntry(installDir, manifest);
            }

            progress?.Report((100, "Kész!"));
            var summary = existingManifest is null
                ? "A telepítés sikeresen befejeződött."
                : "A komponensek és fájlok sikeresen frissítve.";
            return new InstallResult(true, summary, warnings, manifest);
        }
        catch (Exception ex)
        {
            return new InstallResult(false, $"Hiba történt a telepítés során: {ex.Message}", warnings, null);
        }
    }

    public static async Task<InstallResult> ExecuteUninstallAsync(
        UninstallOptions opts,
        IProgress<(int Percent, string Status)>? progress = null)
    {
        var warnings = new List<string>();
        var installDir = Path.GetFullPath(opts.InstallDirectory);

        try
        {
            if (!opts.SandboxMode)
            {
                progress?.Report((15, "Futó folyamatok leállítása..."));
                await StopRunningAppsAsync();

                progress?.Report((35, "Windows 11 Widget eltávolítása..."));
                var err = await RunWidgetPowerShellAsync("unregister", installDir);
                if (!string.IsNullOrWhiteSpace(err))
                    warnings.Add($"Widget eltávolítási megjegyzés: {err}");

                progress?.Report((55, "Parancsikonok és Windows-bejegyzések törlése..."));
                RemoveAllShortcuts();
                RemoveStartupEntry();
                RemoveUninstallEntry();
            }

            progress?.Report((75, "Telepített fájlok eltávolítása..."));
            DeleteDirectoryClean(Path.Combine(installDir, "tray"));
            DeleteDirectoryClean(Path.Combine(installDir, "desktop"));
            DeleteDirectoryClean(Path.Combine(installDir, "widget"));
            ShellShortcutHelper.TryDeleteFile(Path.Combine(installDir, InstallManifestService.ManifestFileName));

            if (opts.DeleteUserData && !opts.SandboxMode)
            {
                progress?.Report((88, "Felhasználói adatok törlése..."));
                var dataDir = SettingsAndStartupService.ResolveSharedDataDirectory();
                DeleteDirectoryClean(dataDir);
            }

            if (opts.ScheduleSelfDelete && !opts.SandboxMode)
            {
                SchedulePostExitCleanup(installDir);
            }

            progress?.Report((100, "Eltávolítás kész."));
            return new InstallResult(true, "Az Antigravity HUD sikeresen eltávolítva.", warnings, null);
        }
        catch (Exception ex)
        {
            return new InstallResult(false, $"Hiba az eltávolítás során: {ex.Message}", warnings, null);
        }
    }

    private static void ExtractSelectedFeatures(
        Stream payloadStream,
        string installDir,
        HudFeature features,
        IProgress<(int Percent, string Status)>? progress)
    {
        var activePrefixes = new List<string>();
        if (features.HasFlag(HudFeature.Tray))
        {
            DeleteDirectoryClean(Path.Combine(installDir, "tray"));
            activePrefixes.Add("tray/");
        }
        if (features.HasFlag(HudFeature.Desktop))
        {
            DeleteDirectoryClean(Path.Combine(installDir, "desktop"));
            activePrefixes.Add("desktop/");
        }
        if (features.HasFlag(HudFeature.Widget))
        {
            DeleteDirectoryClean(Path.Combine(installDir, "widget"));
            activePrefixes.Add("widget/");
        }

        using var archive = new ZipArchive(payloadStream, ZipArchiveMode.Read, leaveOpen: false);
        var entries = archive.Entries
            .Where(e =>
            {
                var norm = e.FullName.Replace('\\', '/');
                return activePrefixes.Any(p => norm.StartsWith(p, StringComparison.OrdinalIgnoreCase));
            })
            .ToList();

        int total = Math.Max(1, entries.Count);
        int done = 0;
        var rootFull = Path.GetFullPath(installDir);
        if (!rootFull.EndsWith(Path.DirectorySeparatorChar))
            rootFull += Path.DirectorySeparatorChar;

        foreach (var entry in entries)
        {
            done++;
            var relPath = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
            var destPath = Path.GetFullPath(Path.Combine(installDir, relPath));

            // Zip-slip traversal guard
            if (!destPath.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Érvénytelen archívum útvonal: {entry.FullName}");

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destPath);
                continue;
            }

            var parent = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(parent))
                Directory.CreateDirectory(parent);

            entry.ExtractToFile(destPath, overwrite: true);

            if (done % 10 == 0 || done == total)
            {
                int pct = 40 + (int)Math.Round(34.0 * done / total);
                progress?.Report((pct, $"Fájlok másolása... ({done}/{total})"));
            }
        }
    }

    private static void CopySelfAsMaintainerAndUninstaller(string installDir)
    {
        var selfExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(selfExe) || !File.Exists(selfExe))
            return;

        var targetSetup = Path.Combine(installDir, InstallManifestService.SetupExeName);
        var targetUninstall = Path.Combine(installDir, InstallManifestService.UninstallExeName);

        if (!PathsEqual(selfExe, targetSetup))
        {
            try { File.Copy(selfExe, targetSetup, overwrite: true); } catch { }
        }

        if (!PathsEqual(selfExe, targetUninstall))
        {
            try { File.Copy(selfExe, targetUninstall, overwrite: true); } catch { }
        }
    }

    private static void UpdateShortcuts(string installDir, InstallManifest manifest, List<string> warnings)
    {
        var startFolder = ShellShortcutHelper.GetStartMenuFolder();
        ShellShortcutHelper.TryDeleteDirectory(startFolder);

        var trayExe = Path.Combine(installDir, "tray", "AntigravityHUD.exe");
        var deskExe = Path.Combine(installDir, "desktop", "AntigravityHUD.Desktop.exe");
        var setupExe = Path.Combine(installDir, InstallManifestService.SetupExeName);
        var uninstExe = Path.Combine(installDir, InstallManifestService.UninstallExeName);

        void CreateOrWarn(string lnkPath, string target, string? arguments, string description, string iconPath)
        {
            if (!ShellShortcutHelper.CreateShortcut(lnkPath, target, arguments, workingDirectory: null, description, iconPath, out var err))
            {
                var name = Path.GetFileName(lnkPath);
                warnings.Add(string.IsNullOrWhiteSpace(err)
                    ? $"Parancsikon létrehozása sikertelen: {name}"
                    : $"Parancsikon létrehozása sikertelen ({name}): {err}");
            }
        }

        if (manifest.CreateStartMenuShortcuts)
        {
            Directory.CreateDirectory(startFolder);
            if (manifest.TrayInstalled && File.Exists(trayExe))
                CreateOrWarn(Path.Combine(startFolder, "Antigravity HUD.lnk"), trayExe, arguments: null, "Antigravity HUD tálca gyorspanel", trayExe);
            if (manifest.DesktopInstalled && File.Exists(deskExe))
                CreateOrWarn(Path.Combine(startFolder, "Antigravity HUD Dashboard.lnk"), deskExe, arguments: null, "Antigravity HUD WinUI 3 Dashboard", deskExe);

            CreateOrWarn(Path.Combine(startFolder, "Telepítés módosítása.lnk"), setupExe, "--modify", "Komponensek hozzáadása vagy eltávolítása", setupExe);
            CreateOrWarn(Path.Combine(startFolder, "Eltávolítás.lnk"), uninstExe, arguments: null, "Antigravity HUD eltávolítása", uninstExe);
        }

        var desktop = ShellShortcutHelper.GetDesktopFolder();
        var trayLnk = Path.Combine(desktop, "Antigravity HUD.lnk");
        var deskLnk = Path.Combine(desktop, "Antigravity HUD Dashboard.lnk");
        ShellShortcutHelper.TryDeleteFile(trayLnk);
        ShellShortcutHelper.TryDeleteFile(deskLnk);

        if (manifest.CreateDesktopShortcut)
        {
            if (manifest.TrayInstalled && File.Exists(trayExe))
                CreateOrWarn(trayLnk, trayExe, arguments: null, "Antigravity HUD tálca gyorspanel", trayExe);
            if (manifest.DesktopInstalled && File.Exists(deskExe))
                CreateOrWarn(deskLnk, deskExe, arguments: null, "Antigravity HUD WinUI 3 Dashboard", deskExe);
        }
    }

    private static void RemoveAllShortcuts()
    {
        ShellShortcutHelper.TryDeleteDirectory(ShellShortcutHelper.GetStartMenuFolder());
        var desktop = ShellShortcutHelper.GetDesktopFolder();
        ShellShortcutHelper.TryDeleteFile(Path.Combine(desktop, "Antigravity HUD.lnk"));
        ShellShortcutHelper.TryDeleteFile(Path.Combine(desktop, "Antigravity HUD Dashboard.lnk"));
    }

    private static void UpdateStartupEntry(string installDir, InstallManifest manifest)
    {
        var storage = new SettingsAndStartupService();
        if (!manifest.StartWithWindows)
        {
            storage.SetStartupEnabled(false);
            return;
        }

        var trayExe = Path.Combine(installDir, "tray", "AntigravityHUD.exe");
        var deskExe = Path.Combine(installDir, "desktop", "AntigravityHUD.Desktop.exe");
        if (manifest.TrayInstalled && File.Exists(trayExe))
            storage.SetStartupEnabled(true, trayExe);
        else if (manifest.DesktopInstalled && File.Exists(deskExe))
            storage.SetStartupEnabled(true, deskExe);
        else
            storage.SetStartupEnabled(false);
    }

    private static void RemoveStartupEntry()
    {
        try
        {
            var storage = new SettingsAndStartupService();
            storage.SetStartupEnabled(false);
        }
        catch { }
    }

    private static void RegisterUninstallEntry(string installDir, InstallManifest manifest)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(InstallManifestService.UninstallRegistryPath, writable: true);
            if (key is null) return;

            var setupExe = Path.Combine(installDir, InstallManifestService.SetupExeName);
            var uninstExe = Path.Combine(installDir, InstallManifestService.UninstallExeName);
            var trayExe = Path.Combine(installDir, "tray", "AntigravityHUD.exe");
            var deskExe = Path.Combine(installDir, "desktop", "AntigravityHUD.Desktop.exe");
            var iconExe = File.Exists(trayExe) ? trayExe : File.Exists(deskExe) ? deskExe : setupExe;

            long sizeKb = EstimateDirectorySizeKb(installDir);

            key.SetValue("DisplayName", "Antigravity HUD", RegistryValueKind.String);
            key.SetValue("DisplayVersion", manifest.Version, RegistryValueKind.String);
            key.SetValue("Publisher", "Lionel Vasko", RegistryValueKind.String);
            key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
            key.SetValue("DisplayIcon", iconExe, RegistryValueKind.String);
            key.SetValue("UninstallString", $"\"{uninstExe}\"", RegistryValueKind.String);
            key.SetValue("QuietUninstallString", $"\"{uninstExe}\" --uninstall --silent", RegistryValueKind.String);
            key.SetValue("ModifyPath", $"\"{setupExe}\" --modify", RegistryValueKind.String);
            key.SetValue("EstimatedSize", (int)Math.Clamp(sizeKb, 1024, int.MaxValue), RegistryValueKind.DWord);
            key.SetValue("NoModify", 0, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 0, RegistryValueKind.DWord);
            key.SetValue("URLInfoAbout", "https://github.com/lionelvasko/AntigravityHUD", RegistryValueKind.String);
        }
        catch { }
    }

    private static void RemoveUninstallEntry()
    {
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(InstallManifestService.UninstallRegistryPath, throwOnMissingSubKey: false);
        }
        catch { }
    }

    private static async Task StopRunningAppsAsync()
    {
        foreach (var name in ManagedProcessNames)
        {
            try
            {
                var procs = Process.GetProcessesByName(name);
                foreach (var p in procs)
                {
                    try
                    {
                        if (p.Id == Environment.ProcessId) continue;
                        p.CloseMainWindow();
                    }
                    catch { }
                }
            }
            catch { }
        }

        await Task.Delay(700);

        foreach (var name in ManagedProcessNames)
        {
            try
            {
                var procs = Process.GetProcessesByName(name);
                foreach (var p in procs)
                {
                    try
                    {
                        if (p.Id == Environment.ProcessId) continue;
                        if (!p.HasExited)
                            p.Kill(entireProcessTree: true);
                    }
                    catch { }
                    finally
                    {
                        p.Dispose();
                    }
                }
            }
            catch { }
        }
    }

    private static async Task<string?> RunWidgetPowerShellAsync(string action, string installDir)
    {
        string script = action == "register"
            ? $"$ErrorActionPreference='Stop'; $existing = Get-AppxPackage -Name '{InstallManifestService.WidgetPackageName}' -ErrorAction SilentlyContinue; if ($existing) {{ Remove-AppxPackage -Package $existing.PackageFullName }}; Add-AppxPackage -Register '{Path.Combine(installDir, "widget", "AppxManifest.xml").Replace("'", "''")}'; Stop-Process -Name Widgets -Force -ErrorAction SilentlyContinue"
            : $"$ErrorActionPreference='Stop'; $existing = Get-AppxPackage -Name '{InstallManifestService.WidgetPackageName}' -ErrorAction SilentlyContinue; if ($existing) {{ Remove-AppxPackage -Package $existing.PackageFullName; Stop-Process -Name Widgets -Force -ErrorAction SilentlyContinue }}";

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            psi.ArgumentList.Add("-NoProfile");
            psi.ArgumentList.Add("-ExecutionPolicy");
            psi.ArgumentList.Add("Bypass");
            psi.ArgumentList.Add("-Command");
            psi.ArgumentList.Add(script);

            using var proc = Process.Start(psi);
            if (proc is null) return "PowerShell indítása sikertelen.";
            var stderrTask = proc.StandardError.ReadToEndAsync();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            await proc.WaitForExitAsync(cts.Token);
            var stderr = await stderrTask;
            return proc.ExitCode == 0 ? null : (string.IsNullOrWhiteSpace(stderr) ? $"Kilépési kód: {proc.ExitCode}" : stderr.Trim());
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private static void SchedulePostExitCleanup(string installDir)
    {
        try
        {
            var leaf = Path.GetFileName(installDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var cmd = leaf.Equals("AntigravityHUD", StringComparison.OrdinalIgnoreCase)
                ? $"ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"{installDir}\""
                : $"ping 127.0.0.1 -n 3 >nul & del /f /q \"{Path.Combine(installDir, InstallManifestService.SetupExeName)}\" \"{Path.Combine(installDir, InstallManifestService.UninstallExeName)}\"";

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c {cmd}",
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
        catch { }
    }

    private static void DeleteDirectoryClean(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch { }
    }

    private static long EstimateDirectorySizeKb(string dir)
    {
        try
        {
            long bytes = Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
                .Sum(f => new FileInfo(f).Length);
            return bytes / 1024;
        }
        catch
        {
            return 20480;
        }
    }

    private static bool PathsEqual(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    public static void LaunchInstalledApps(InstallManifest manifest)
    {
        if (manifest.TrayInstalled)
        {
            var trayExe = Path.Combine(manifest.InstallDirectory, "tray", "AntigravityHUD.exe");
            if (File.Exists(trayExe))
            {
                try { Process.Start(new ProcessStartInfo(trayExe) { UseShellExecute = true }); } catch { }
            }
        }
        else if (manifest.DesktopInstalled)
        {
            var deskExe = Path.Combine(manifest.InstallDirectory, "desktop", "AntigravityHUD.Desktop.exe");
            if (File.Exists(deskExe))
            {
                try { Process.Start(new ProcessStartInfo(deskExe) { UseShellExecute = true }); } catch { }
            }
        }
    }
}
