using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace AntigravityHUD.Installer.Core;

internal static class ShellShortcutHelper
{
    private const string StartMenuFolderName = "Antigravity HUD";

    public static string GetStartMenuFolder() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            StartMenuFolderName);

    public static string GetDesktopFolder() =>
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    public static bool CreateShortcut(
        string shortcutPath,
        string targetPath,
        string? arguments = null,
        string? workingDirectory = null,
        string? description = null,
        string? iconPath = null) =>
        CreateShortcut(shortcutPath, targetPath, arguments, workingDirectory, description, iconPath, out _);

    public static bool CreateShortcut(
        string shortcutPath,
        string targetPath,
        string? arguments,
        string? workingDirectory,
        string? description,
        string? iconPath,
        out string? error)
    {
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
        {
            return CreateShortcutOnSta(shortcutPath, targetPath, arguments, workingDirectory, description, iconPath, out error);
        }

        bool ok = false;
        string? threadErr = null;
        var thread = new Thread(() =>
        {
            ok = CreateShortcutOnSta(shortcutPath, targetPath, arguments, workingDirectory, description, iconPath, out threadErr);
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        error = threadErr;
        return ok;
    }

    private static bool CreateShortcutOnSta(
        string shortcutPath,
        string targetPath,
        string? arguments,
        string? workingDirectory,
        string? description,
        string? iconPath,
        out string? error)
    {
        object? shell = null;
        object? shortcut = null;
        try
        {
            var dir = Path.GetDirectoryName(shortcutPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null)
            {
                error = "A WScript.Shell COM objektum nem érhető el ezen a rendszeren.";
                return false;
            }

            shell = Activator.CreateInstance(shellType);
            if (shell is null)
            {
                error = "Nem sikerült példányosítani a WScript.Shell COM objektumot.";
                return false;
            }

            shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                binder: null,
                target: shell,
                args: [shortcutPath]);

            if (shortcut is null)
            {
                error = "A WScript.Shell.CreateShortcut hívás üres eredményt adott.";
                return false;
            }

            var shortcutType = shortcut.GetType();
            shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, [targetPath]);

            if (!string.IsNullOrWhiteSpace(arguments))
                shortcutType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, [arguments]);

            var workDir = !string.IsNullOrWhiteSpace(workingDirectory)
                ? workingDirectory
                : Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrWhiteSpace(workDir))
                shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, [workDir]);

            if (!string.IsNullOrWhiteSpace(description))
                shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, [description]);

            if (!string.IsNullOrWhiteSpace(iconPath) && File.Exists(iconPath))
                shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, [$"{iconPath},0"]);

            shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, args: null);

            if (!File.Exists(shortcutPath))
            {
                error = $"A parancsikon fájl nem jött létre: {shortcutPath}";
                return false;
            }

            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.InnerException?.Message ?? ex.Message;
            return false;
        }
        finally
        {
            if (shortcut is not null && Marshal.IsComObject(shortcut))
                Marshal.FinalReleaseComObject(shortcut);
            if (shell is not null && Marshal.IsComObject(shell))
                Marshal.FinalReleaseComObject(shell);
        }
    }

    public static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    public static void TryDeleteDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); } catch { }
    }
}
