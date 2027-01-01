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
    internal const string AppModelPackagesRegistryPath =
        @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

    private static readonly string[] ManagedProcessNames =
    [
        "AntigravityHUD",
        "AntigravityHUD.Desktop",
        "AntigravityHUD.WidgetProvider"
    ];

    internal static bool IsWidgetPackageRegisteredFromNames(IEnumerable<string> packageKeyNames)
    {
        var prefix = InstallManifestService.WidgetPackageName + "_";
        return packageKeyNames.Any(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsWidgetPackageRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppModelPackagesRegistryPath, writable: false);
            if (key is null) return false;
            return IsWidgetPackageRegisteredFromNames(key.GetSubKeyNames());
        }
        catch
        {
            return false;
        }
    }

    internal static string BuildWidgetPowerShellScript(string action)
    {
        if (string.Equals(action, "register", StringComparison.OrdinalIgnoreCase))
        {
            return
                "$ErrorActionPreference='Stop'; " +
                "$ProgressPreference='SilentlyContinue'; " +
                "Stop-Process -Name AntigravityHUD.WidgetProvider, Widgets, WidgetService -Force -ErrorAction SilentlyContinue; " +
                "$existing = @(Get-AppxPackage -Name $env:AGY_WIDGET_PKG -ErrorAction SilentlyContinue); " +
                "foreach ($pkg in $existing) { Remove-AppxPackage -Package $pkg.PackageFullName }; " +
                "Add-AppxPackage -Register $env:AGY_WIDGET_MANIFEST -ForceApplicationShutdown -ForceUpdateFromAnyVersion; " +
                "$registered = Get-AppxPackage -Name $env:AGY_WIDGET_PKG -ErrorAction SilentlyContinue; " +
                "if (-not $registered) { throw 'Widget package was not found after Add-AppxPackage -Register.' }; " +
                "Stop-Process -Name Widgets, WidgetService -Force -ErrorAction SilentlyContinue";
        }

        return
            "$ErrorActionPreference='Stop'; " +
            "$ProgressPreference='SilentlyContinue'; " +
            "Stop-Process -Name AntigravityHUD.WidgetProvider, Widgets, WidgetService -Force -ErrorAction SilentlyContinue; " +
            "$existing = @(Get-AppxPackage -Name $env:AGY_WIDGET_PKG -ErrorAction SilentlyContinue); " +
            "foreach ($pkg in $existing) { Remove-AppxPackage -Package $pkg.PackageFullName }; " +
            "if ($existing.Count -gt 0) { Stop-Process -Name Widgets, WidgetService -Force -ErrorAction SilentlyContinue }";
    }

    internal static string FormatWidgetRegistrationWarning(string errorDetail)
    {
        var collapsed = string.Join(
            ' ',
            errorDetail.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var clean = collapsed.Length > 300 ? collapsed[..300] + "..." : collapsed;

        bool isDeveloperModeError =
            errorDetail.Contains("0x80073CFF", StringComparison.OrdinalIgnoreCase) ||
            errorDetail.Contains("0x80073CFD", StringComparison.OrdinalIgnoreCase) ||
            errorDetail.Contains("Developer Mode", StringComparison.OrdinalIgnoreCase) ||
            errorDetail.Contains("sideload", StringComparison.OrdinalIgnoreCase);

        if (isDeveloperModeError)
        {
            return
                "Widget files were copied, but registering with Windows 11 requires Developer Mode " +
                $"(Settings → System → For developers). Re-run Setup afterward to enable it. Details: {clean}";
        }

        return
            "Widget files were copied, but registering with Windows 11 failed. " +
            $"Ensure Developer Mode is enabled and re-run Setup. Details: {clean}";
    }

    private static void TryAppendInstallLog(string message)
    {
        try
        {
            var dir = SettingsAndStartupService.ResolveSharedDataDirectory();
            Directory.CreateDirectory(dir);
            var logPath = Path.Combine(dir, "installer.log");
            File.AppendAllText(logPath, $"[{DateTimeOffset.UtcNow:O}] {message}{Environment.NewLine}");
        }
        catch { }
    }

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
            return new InstallResult(false, "Select at least one component to install.", warnings, null);

        var installDir = Path.GetFullPath(opts.InstallDirectory);
        var version = string.IsNullOrWhiteSpace(opts.AppVersion)
            ? AppUpdateService.GetCurrentAppVersion()
            : opts.AppVersion;

        try
        {
            progress?.Report((5, "Preparing installation plan..."));
            var existingManifest = InstallManifestService.LoadManifest(installDir);
            var existingFeatures = existingManifest?.GetFeatures() ?? HudFeature.None;
            var diff = InstallManifestService.ComputeFeatureDiff(existingFeatures, opts.Features);

            if (!opts.SandboxMode)
            {
                progress?.Report((12, "Stopping running Antigravity HUD processes..."));
                await StopRunningAppsAsync();
            }

            Directory.CreateDirectory(installDir);

            bool widgetUnregistered = false;

            // 1. Remove unchecked features cleanly
            if (diff.ToRemove != HudFeature.None)
            {
                progress?.Report((24, "Removing unselected components..."));
                if (diff.ToRemove.HasFlag(HudFeature.Widget))
                {
                    if (!opts.SandboxMode)
                    {
                        var err = await RunWidgetPowerShellAsync("unregister", installDir);
                        widgetUnregistered = true;
                        if (!string.IsNullOrWhiteSpace(err))
                        {
                            warnings.Add($"Widget unregister note: {err}");
                            TryAppendInstallLog($"Widget unregister (remove) warning: {err}");
                        }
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

            // Unregister existing Widget AppX before deleting/replacing widget/ binaries on update/reinstall
            if (!opts.SandboxMode &&
                !widgetUnregistered &&
                opts.Features.HasFlag(HudFeature.Widget) &&
                (existingFeatures.HasFlag(HudFeature.Widget) || IsWidgetPackageRegistered()))
            {
                progress?.Report((32, "Unregistering previous Windows 11 Widget..."));
                var preUnregErr = await RunWidgetPowerShellAsync("unregister", installDir);
                if (!string.IsNullOrWhiteSpace(preUnregErr))
                {
                    TryAppendInstallLog($"Widget unregister (pre-update) warning: {preUnregErr}");
                }
            }

            // 2. Extract all selected features fresh so updates never leave stale binaries
            progress?.Report((40, "Extracting selected components..."));
            using var payloadStream = OpenPayloadStream(opts.PayloadZipPathOverride);
            if (payloadStream is null)
            {
                return new InstallResult(false, "Installer payload (payload.zip) was not found in this build.", warnings, null);
            }

            ExtractSelectedFeatures(payloadStream, installDir, opts.Features, progress);

            // 3. Register Widget if selected
            if (opts.Features.HasFlag(HudFeature.Widget))
            {
                var widgetDir = Path.Combine(installDir, "widget");
                Directory.CreateDirectory(Path.Combine(widgetDir, "Public"));
                if (!opts.SandboxMode)
                {
                    progress?.Report((78, "Registering Windows 11 Widget..."));
                    var widgetErr = await RunWidgetPowerShellAsync("register", installDir);
                    if (!string.IsNullOrWhiteSpace(widgetErr))
                    {
                        warnings.Add(FormatWidgetRegistrationWarning(widgetErr));
                        TryAppendInstallLog($"Widget register failed: {widgetErr}");
                    }
                }
            }

            // 4. Copy Setup & Uninstall binaries into install folder
            progress?.Report((86, "Saving maintainer and uninstaller binaries..."));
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
                progress?.Report((93, "Updating shortcuts and Windows entries..."));
                UpdateShortcuts(installDir, manifest, warnings);
                UpdateStartupEntry(installDir, manifest);
                RegisterUninstallEntry(installDir, manifest);
            }

            progress?.Report((100, "Done!"));
            var summary = existingManifest is null
                ? "Installation completed successfully."
                : "Components and files updated successfully.";
            return new InstallResult(true, summary, warnings, manifest);
        }
        catch (Exception ex)
        {
            if (!opts.SandboxMode)
                TryAppendInstallLog($"Install failed: {ex}");
            return new InstallResult(false, $"Installation failed: {ex.Message}", warnings, null);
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
                progress?.Report((15, "Stopping running processes..."));
                await StopRunningAppsAsync();

                progress?.Report((35, "Unregistering Windows 11 Widget..."));
                var err = await RunWidgetPowerShellAsync("unregister", installDir);
                if (!string.IsNullOrWhiteSpace(err))
                    warnings.Add($"Widget unregister note: {err}");

                progress?.Report((55, "Removing shortcuts and Windows entries..."));
                RemoveAllShortcuts();
                RemoveStartupEntry();
                RemoveUninstallEntry();
            }

            progress?.Report((75, "Removing installed files..."));
            DeleteDirectoryClean(Path.Combine(installDir, "tray"));
            DeleteDirectoryClean(Path.Combine(installDir, "desktop"));
            DeleteDirectoryClean(Path.Combine(installDir, "widget"));
            ShellShortcutHelper.TryDeleteFile(Path.Combine(installDir, InstallManifestService.ManifestFileName));

            if (opts.DeleteUserData && !opts.SandboxMode)
            {
                progress?.Report((88, "Deleting user data..."));
                var dataDir = SettingsAndStartupService.ResolveSharedDataDirectory();
                DeleteDirectoryClean(dataDir);
            }

            if (opts.ScheduleSelfDelete && !opts.SandboxMode)
            {
                SchedulePostExitCleanup(installDir);
            }

            progress?.Report((100, "Uninstall complete."));
            return new InstallResult(true, "Antigravity HUD has been uninstalled successfully.", warnings, null);
        }
        catch (Exception ex)
        {
            return new InstallResult(false, $"Uninstall failed: {ex.Message}", warnings, null);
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

        const int MaxEntryCount = 5000;
        const long MaxTotalBytes = 512L * 1024 * 1024;

        using var archive = new ZipArchive(payloadStream, ZipArchiveMode.Read, leaveOpen: false);
        var entries = archive.Entries
            .Where(e =>
            {
                var norm = e.FullName.Replace('\\', '/');
                return activePrefixes.Any(p => norm.StartsWith(p, StringComparison.OrdinalIgnoreCase));
            })
            .ToList();

        if (entries.Count > MaxEntryCount)
            throw new InvalidOperationException($"Archive contains too many entries ({entries.Count} > {MaxEntryCount}).");

        int total = Math.Max(1, entries.Count);
        int done = 0;
        long totalBytes = 0;
        var buffer = new byte[81920];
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
                throw new InvalidOperationException($"Invalid archive entry path: {entry.FullName}");

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destPath);
                continue;
            }

            var parent = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(parent))
                Directory.CreateDirectory(parent);

            try
            {
                using var entryStream = entry.Open();
                using var destStream = File.Create(destPath);
                int read;
                while ((read = entryStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    totalBytes += read;
                    if (totalBytes > MaxTotalBytes)
                        throw new InvalidOperationException("Archive exceeds maximum allowed extracted size.");
                    destStream.Write(buffer, 0, read);
                }
            }
            catch
            {
                ShellShortcutHelper.TryDeleteFile(destPath);
                throw;
            }

            if (done % 10 == 0 || done == total)
            {
                int pct = 40 + (int)Math.Round(34.0 * done / total);
                progress?.Report((pct, $"Copying files... ({done}/{total})"));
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
                    ? $"Failed to create shortcut: {name}"
                    : $"Failed to create shortcut ({name}): {err}");
            }
        }

        if (manifest.CreateStartMenuShortcuts)
        {
            Directory.CreateDirectory(startFolder);
            if (manifest.TrayInstalled && File.Exists(trayExe))
                CreateOrWarn(Path.Combine(startFolder, "Antigravity HUD.lnk"), trayExe, arguments: null, "Antigravity HUD system tray flyout", trayExe);
            if (manifest.DesktopInstalled && File.Exists(deskExe))
                CreateOrWarn(Path.Combine(startFolder, "Antigravity HUD Dashboard.lnk"), deskExe, arguments: null, "Antigravity HUD WinUI 3 Dashboard", deskExe);

            CreateOrWarn(Path.Combine(startFolder, "Modify Installation.lnk"), setupExe, "--modify", "Add or remove Antigravity HUD components", setupExe);
            CreateOrWarn(Path.Combine(startFolder, "Uninstall.lnk"), uninstExe, arguments: null, "Uninstall Antigravity HUD", uninstExe);
        }

        var desktop = ShellShortcutHelper.GetDesktopFolder();
        var trayLnk = Path.Combine(desktop, "Antigravity HUD.lnk");
        var deskLnk = Path.Combine(desktop, "Antigravity HUD Dashboard.lnk");
        ShellShortcutHelper.TryDeleteFile(trayLnk);
        ShellShortcutHelper.TryDeleteFile(deskLnk);

        if (manifest.CreateDesktopShortcut)
        {
            if (manifest.TrayInstalled && File.Exists(trayExe))
                CreateOrWarn(trayLnk, trayExe, arguments: null, "Antigravity HUD system tray flyout", trayExe);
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
                    finally
                    {
                        p.Dispose();
                    }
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
        var script = BuildWidgetPowerShellScript(action);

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
            psi.Environment["AGY_WIDGET_PKG"] = InstallManifestService.WidgetPackageName;
            psi.Environment["AGY_WIDGET_MANIFEST"] = Path.Combine(installDir, "widget", "AppxManifest.xml");

            psi.ArgumentList.Add("-NoProfile");
            psi.ArgumentList.Add("-NonInteractive");
            psi.ArgumentList.Add("-ExecutionPolicy");
            psi.ArgumentList.Add("Bypass");
            psi.ArgumentList.Add("-Command");
            psi.ArgumentList.Add(script);

            using var proc = Process.Start(psi);
            if (proc is null) return "Failed to start PowerShell.";
            var stdoutTask = proc.StandardOutput.ReadToEndAsync();
            var stderrTask = proc.StandardError.ReadToEndAsync();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            try
            {
                await proc.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                try { proc.Kill(entireProcessTree: true); } catch { }
                return "PowerShell timed out while updating Windows 11 Widget registration.";
            }
            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            if (proc.ExitCode == 0) return null;
            if (!string.IsNullOrWhiteSpace(stderr)) return stderr.Trim();
            if (!string.IsNullOrWhiteSpace(stdout)) return stdout.Trim();
            return $"Exit code: {proc.ExitCode}";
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
            var fullDir = Path.GetFullPath(installDir);
            var leaf = Path.GetFileName(fullDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            bool removeWholeDir = leaf.Equals("AntigravityHUD", StringComparison.OrdinalIgnoreCase);

            const string cleanupDirScript =
                "Start-Sleep -Seconds 3; " +
                "if (Test-Path -LiteralPath $env:AGY_CLEANUP_DIR) { " +
                "Remove-Item -LiteralPath $env:AGY_CLEANUP_DIR -Recurse -Force -ErrorAction SilentlyContinue }";

            const string cleanupFilesScript =
                "Start-Sleep -Seconds 3; " +
                "$s = Join-Path $env:AGY_CLEANUP_DIR $env:AGY_SETUP_NAME; " +
                "$u = Join-Path $env:AGY_CLEANUP_DIR $env:AGY_UNINST_NAME; " +
                "if (Test-Path -LiteralPath $s) { Remove-Item -LiteralPath $s -Force -ErrorAction SilentlyContinue }; " +
                "if (Test-Path -LiteralPath $u) { Remove-Item -LiteralPath $u -Force -ErrorAction SilentlyContinue }";

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.Environment["AGY_CLEANUP_DIR"] = fullDir;
            psi.Environment["AGY_SETUP_NAME"] = InstallManifestService.SetupExeName;
            psi.Environment["AGY_UNINST_NAME"] = InstallManifestService.UninstallExeName;

            psi.ArgumentList.Add("-NoProfile");
            psi.ArgumentList.Add("-NonInteractive");
            psi.ArgumentList.Add("-WindowStyle");
            psi.ArgumentList.Add("Hidden");
            psi.ArgumentList.Add("-Command");
            psi.ArgumentList.Add(removeWholeDir ? cleanupDirScript : cleanupFilesScript);

            Process.Start(psi);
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
