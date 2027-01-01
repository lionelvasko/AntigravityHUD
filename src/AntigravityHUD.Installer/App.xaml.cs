using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using AntigravityHUD.Installer.Core;
using AntigravityHUD.Installer.UI;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Services;

namespace AntigravityHUD.Installer;

public enum InstallerLaunchMode
{
    Install,
    Modify,
    Uninstall
}

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = e.Args;

        if (HasFlag(args, "--self-test"))
        {
            int code = await RunSelfTestAsync(GetArgValue(args, "--payload"));
            Shutdown(code);
            return;
        }

        if (HasFlag(args, "--silent"))
        {
            int code = await RunSilentModeAsync(args);
            Shutdown(code);
            return;
        }

        // Detect GUI mode
        var exeName = Path.GetFileName(Environment.ProcessPath ?? "");
        var installedDir = InstallManifestService.GetInstalledDirectory();
        InstallerLaunchMode mode;

        if (HasFlag(args, "--uninstall") || exeName.Equals(InstallManifestService.UninstallExeName, StringComparison.OrdinalIgnoreCase))
        {
            mode = InstallerLaunchMode.Uninstall;
        }
        else if (HasFlag(args, "--modify") || !string.IsNullOrWhiteSpace(installedDir))
        {
            mode = InstallerLaunchMode.Modify;
        }
        else
        {
            mode = InstallerLaunchMode.Install;
        }

        var win = new InstallerWindow(mode, installedDir, GetArgValue(args, "--payload"));
        MainWindow = win;
        win.Show();
    }

    private static async Task<int> RunSilentModeAsync(string[] args)
    {
        try
        {
            bool isUninstall = HasFlag(args, "--uninstall");
            bool isUpdate = HasFlag(args, "--update");
            bool deleteData = HasFlag(args, "--delete-data");
            bool relaunchTray = HasFlag(args, "--relaunch-tray");
            bool relaunchDesktop = HasFlag(args, "--relaunch-desktop");

            var installedDir = InstallManifestService.GetInstalledDirectory();
            var targetDir = GetArgValue(args, "--dir")
                            ?? installedDir
                            ?? InstallManifestService.GetDefaultInstallDirectory();

            if (isUninstall)
            {
                var res = await InstallerEngine.ExecuteUninstallAsync(new UninstallOptions(
                    InstallDirectory: targetDir,
                    DeleteUserData: deleteData,
                    SandboxMode: HasFlag(args, "--sandbox"),
                    ScheduleSelfDelete: !HasFlag(args, "--sandbox")));
                return res.Success ? 0 : 1;
            }

            var existing = InstallManifestService.LoadManifest(targetDir);
            var rawFeatures = GetArgValue(args, "--features");
            var features = !string.IsNullOrWhiteSpace(rawFeatures)
                ? InstallManifestService.ParseFeaturesArg(rawFeatures)
                : existing?.GetFeatures() ?? HudFeature.All;

            if (string.IsNullOrWhiteSpace(rawFeatures) &&
                !HasFlag(args, "--sandbox") &&
                InstallerEngine.IsWidgetPackageRegistered())
            {
                features |= HudFeature.Widget;
            }

            if (features == HudFeature.None)
                features = HudFeature.Tray | HudFeature.Desktop;

            var result = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
                InstallDirectory: targetDir,
                Features: features,
                CreateStartMenuShortcuts: existing?.CreateStartMenuShortcuts ?? true,
                CreateDesktopShortcut: existing?.CreateDesktopShortcut ?? false,
                StartWithWindows: existing?.StartWithWindows ?? true,
                PayloadZipPathOverride: GetArgValue(args, "--payload"),
                SandboxMode: HasFlag(args, "--sandbox")));

            if (result.Success && isUpdate && !HasFlag(args, "--sandbox"))
            {
                if (relaunchTray && features.HasFlag(HudFeature.Tray))
                {
                    var exe = Path.Combine(targetDir, "tray", "AntigravityHUD.exe");
                    if (File.Exists(exe))
                        Process.Start(new ProcessStartInfo(exe) { Arguments = "--minimized", UseShellExecute = true });
                }
                if (relaunchDesktop && features.HasFlag(HudFeature.Desktop))
                {
                    var exe = Path.Combine(targetDir, "desktop", "AntigravityHUD.Desktop.exe");
                    if (File.Exists(exe))
                        Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
                }
            }

            return result.Success ? 0 : 1;
        }
        catch
        {
            return 1;
        }
    }

    private static async Task<int> RunSelfTestAsync(string? payloadOverride)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"AntigravityHUD_InstallerSelfTest_{Guid.NewGuid():N}");
        try
        {
            bool hasPayload = InstallerEngine.HasPayloadAvailable(payloadOverride);
            if (!hasPayload)
                return WriteSelfTestReport(false, "Payload zip not found", null);

            // 1. Fresh install: Tray | Desktop
            var installRes = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
                InstallDirectory: tempRoot,
                Features: HudFeature.Tray | HudFeature.Desktop,
                PayloadZipPathOverride: payloadOverride,
                SandboxMode: true,
                AppVersion: "1.1.0"));

            bool trayInstalled1 = File.Exists(Path.Combine(tempRoot, "tray", "AntigravityHUD.exe"));
            bool desktopInstalled1 = File.Exists(Path.Combine(tempRoot, "desktop", "AntigravityHUD.Desktop.exe"));
            bool widgetInstalled1 = Directory.Exists(Path.Combine(tempRoot, "widget"));
            bool setupCopied = File.Exists(Path.Combine(tempRoot, InstallManifestService.SetupExeName));
            bool uninstCopied = File.Exists(Path.Combine(tempRoot, InstallManifestService.UninstallExeName));

            var testLnk = Path.Combine(tempRoot, "selftest.lnk");
            var shortcutOk = ShellShortcutHelper.CreateShortcut(
                testLnk,
                Path.Combine(tempRoot, "tray", "AntigravityHUD.exe"),
                arguments: null,
                workingDirectory: null,
                description: "Self-test",
                iconPath: Path.Combine(tempRoot, "tray", "AntigravityHUD.exe"),
                out var shortcutErr);
            bool shortcutCreated = shortcutOk && File.Exists(testLnk) && new FileInfo(testLnk).Length > 0;

            // 2. Modify: Tray | Widget (removes Desktop, adds Widget)
            var modifyRes = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
                InstallDirectory: tempRoot,
                Features: HudFeature.Tray | HudFeature.Widget,
                PayloadZipPathOverride: payloadOverride,
                SandboxMode: true,
                AppVersion: "1.1.0"));

            bool trayKept = File.Exists(Path.Combine(tempRoot, "tray", "AntigravityHUD.exe"));
            bool desktopRemoved = !Directory.Exists(Path.Combine(tempRoot, "desktop"));
            bool widgetAdded = File.Exists(Path.Combine(tempRoot, "widget", "AntigravityHUD.WidgetProvider.exe"));
            bool widgetManifestPresent = File.Exists(Path.Combine(tempRoot, "widget", "AppxManifest.xml"));
            bool widgetPublicDirPresent = Directory.Exists(Path.Combine(tempRoot, "widget", "Public"));

            // 3. Silent update preserving manifest features (Tray | Widget)
            var loaded = InstallManifestService.LoadManifest(tempRoot);
            var updateRes = await InstallerEngine.ExecuteInstallOrModifyAsync(new InstallOptions(
                InstallDirectory: tempRoot,
                Features: loaded?.GetFeatures() ?? HudFeature.None,
                PayloadZipPathOverride: payloadOverride,
                SandboxMode: true,
                AppVersion: "1.2.0"));
            var afterUpdate = InstallManifestService.LoadManifest(tempRoot);

            // 4. Uninstall
            var uninstRes = await InstallerEngine.ExecuteUninstallAsync(new UninstallOptions(
                InstallDirectory: tempRoot,
                DeleteUserData: false,
                SandboxMode: true,
                ScheduleSelfDelete: false));

            bool filesRemoved = !Directory.Exists(Path.Combine(tempRoot, "tray")) &&
                                !Directory.Exists(Path.Combine(tempRoot, "widget")) &&
                                !File.Exists(Path.Combine(tempRoot, InstallManifestService.ManifestFileName));

            bool ok = installRes.Success && trayInstalled1 && desktopInstalled1 && !widgetInstalled1 &&
                      setupCopied && uninstCopied && shortcutCreated &&
                      modifyRes.Success && trayKept && desktopRemoved && widgetAdded &&
                      widgetManifestPresent && widgetPublicDirPresent &&
                      updateRes.Success && afterUpdate?.Version == "1.2.0" &&
                      uninstRes.Success && filesRemoved;

            return WriteSelfTestReport(ok, null, new
            {
                install = new { installRes.Success, trayInstalled1, desktopInstalled1, widgetInstalled1, setupCopied, uninstCopied, shortcutCreated, shortcutErr },
                modify = new { modifyRes.Success, trayKept, desktopRemoved, widgetAdded, widgetManifestPresent, widgetPublicDirPresent },
                update = new { updateRes.Success, version = afterUpdate?.Version, features = afterUpdate?.GetFeatures().ToString() },
                uninstall = new { uninstRes.Success, filesRemoved }
            });
        }
        catch (Exception ex)
        {
            return WriteSelfTestReport(false, ex.ToString(), null);
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); } catch { }
        }
    }

    private static int WriteSelfTestReport(bool ok, string? error, object? details)
    {
        try
        {
            var dir = SettingsAndStartupService.ResolveSharedDataDirectory();
            Directory.CreateDirectory(dir);
            var report = new { ok, error, details };
            File.WriteAllText(
                Path.Combine(dir, "installer-selftest.json"),
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
        return ok ? 0 : 1;
    }

    private static bool HasFlag(string[] args, string flag) =>
        args.Any(a => a.Equals(flag, StringComparison.OrdinalIgnoreCase));

    private static string? GetArgValue(string[] args, string key)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i].Equals(key, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        }
        return null;
    }
}
