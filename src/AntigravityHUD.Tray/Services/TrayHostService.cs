using System.Runtime.InteropServices;
using System.Windows.Interop;
using AntigravityHUD.Shared.Models;
using AntigravityHUD.Shared.Native;
using AntigravityHUD.Shared.Services;

namespace AntigravityHUD.Tray.Services;

public sealed class TrayHostService : IDisposable
{
    private const uint TrayIconId = 1;
    private const int HotkeyId = 0x5A01;

    private const uint MenuOpen = 1001;
    private const uint MenuOpenDesktop = 1006;
    private const uint MenuRefresh = 1002;
    private const uint MenuStartup = 1003;
    private const uint MenuDocs = 1004;
    private const uint MenuExit = 1005;

    private const uint MenuSourceAuto = 1101;
    private const uint MenuSourceGemini = 1102;
    private const uint MenuSourceClaude = 1103;

    private const uint MenuWindowMin = 1111;
    private const uint MenuWindow5h = 1112;
    private const uint MenuWindowWeekly = 1113;

    private const uint MenuLangHu = 1201;
    private const uint MenuLangEn = 1202;
    private const uint MenuLangDe = 1203;

    private readonly HwndSource _source;
    private readonly uint _taskbarCreatedMsg;
    private readonly Func<bool> _isStartupEnabled;
    private readonly Func<UserSettings> _getSettings;

    private IntPtr _currentIcon = IntPtr.Zero;
    private int? _lastPercent = -999;
    private string _lastSourceMode = LocalizationService.SourceAuto;
    private bool _lastTaskbarDark = true;
    private string _lastTooltip = "Antigravity HUD";
    private bool _hotkeyRegistered;
    private bool _disposed;

    public event Action? ToggleRequested;
    public event Action? OpenDesktopRequested;
    public event Action? RefreshRequested;
    public event Action? ToggleStartupRequested;
    public event Action? OpenDocsRequested;
    public event Action? ExitRequested;
    public event Action? ThemeChanged;
    public event Action<string>? TrayMetricSourceSelected;
    public event Action<string>? TrayMetricWindowSelected;
    public event Action<string>? LanguageSelected;

    public TrayHostService(Func<bool> isStartupEnabled, Func<UserSettings> getSettings)
    {
        _isStartupEnabled = isStartupEnabled;
        _getSettings = getSettings;
        _taskbarCreatedMsg = Win32Native.RegisterWindowMessageW("TaskbarCreated");

        var parameters = new HwndSourceParameters("AntigravityHUDTrayHost")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);

        var settings = _getSettings();
        var lang = LocalizationService.NormalizeLanguage(settings.Language);
        var source = LocalizationService.NormalizeTraySource(settings.TrayMetricSource);
        _lastTaskbarDark = Win32Native.IsTaskbarDarkTheme();
        AddTrayIcon(null, source, $"Antigravity HUD\n{LocalizationService.T(lang, "tray.loading")}");
    }

    public void SetGlobalHotkeyEnabled(bool enabled)
    {
        if (_disposed || _source.Handle == IntPtr.Zero) return;

        if (enabled && !_hotkeyRegistered)
        {
            _hotkeyRegistered = Win32Native.RegisterHotKey(
                _source.Handle,
                HotkeyId,
                Win32Native.MOD_ALT | Win32Native.MOD_WIN | Win32Native.MOD_NOREPEAT,
                Win32Native.VK_A);
        }
        else if (!enabled && _hotkeyRegistered)
        {
            Win32Native.UnregisterHotKey(_source.Handle, HotkeyId);
            _hotkeyRegistered = false;
        }
    }

    public void UpdateQuotaStatus(int? percent, string sourceMode, string tooltip)
    {
        if (_disposed) return;
        sourceMode = LocalizationService.NormalizeTraySource(sourceMode);
        _lastTooltip = TruncateTooltip(tooltip);
        bool taskbarDark = Win32Native.IsTaskbarDarkTheme();

        bool iconNeedsRedraw = percent != _lastPercent ||
                               !string.Equals(sourceMode, _lastSourceMode, StringComparison.OrdinalIgnoreCase) ||
                               taskbarDark != _lastTaskbarDark ||
                               _currentIcon == IntPtr.Zero;
        if (iconNeedsRedraw)
        {
            var newIcon = Win32Native.CreateQuotaIcon(percent, taskbarDark, sourceMode);
            if (newIcon != IntPtr.Zero)
            {
                var oldIcon = _currentIcon;
                _currentIcon = newIcon;
                _lastPercent = percent;
                _lastSourceMode = sourceMode;
                _lastTaskbarDark = taskbarDark;

                var nid = BuildNid(Win32Native.NIF_ICON | Win32Native.NIF_TIP | Win32Native.NIF_SHOWTIP);
                nid.hIcon = _currentIcon;
                nid.szTip = _lastTooltip;
                Win32Native.Shell_NotifyIconW(Win32Native.NIM_MODIFY, ref nid);

                if (oldIcon != IntPtr.Zero)
                    Win32Native.DestroyIcon(oldIcon);
                return;
            }
        }

        var tipNid = BuildNid(Win32Native.NIF_TIP | Win32Native.NIF_SHOWTIP);
        tipNid.szTip = _lastTooltip;
        Win32Native.Shell_NotifyIconW(Win32Native.NIM_MODIFY, ref tipNid);
    }

    private void AddTrayIcon(int? percent, string sourceMode, string tooltip)
    {
        _lastTooltip = TruncateTooltip(tooltip);
        _lastPercent = percent;
        _lastSourceMode = LocalizationService.NormalizeTraySource(sourceMode);
        _lastTaskbarDark = Win32Native.IsTaskbarDarkTheme();

        if (_currentIcon != IntPtr.Zero)
        {
            Win32Native.DestroyIcon(_currentIcon);
            _currentIcon = IntPtr.Zero;
        }
        _currentIcon = Win32Native.CreateQuotaIcon(percent, _lastTaskbarDark, _lastSourceMode);

        var nid = BuildNid(Win32Native.NIF_MESSAGE | Win32Native.NIF_ICON | Win32Native.NIF_TIP | Win32Native.NIF_SHOWTIP);
        nid.uCallbackMessage = Win32Native.WM_TRAYICON;
        nid.hIcon = _currentIcon;
        nid.szTip = _lastTooltip;
        bool added = Win32Native.Shell_NotifyIconW(Win32Native.NIM_ADD, ref nid);
        if (!added)
        {
            Thread.Sleep(250);
            Win32Native.Shell_NotifyIconW(Win32Native.NIM_ADD, ref nid);
        }

        nid.uTimeoutOrVersion = Win32Native.NOTIFYICON_VERSION_4;
        Win32Native.Shell_NotifyIconW(Win32Native.NIM_SETVERSION, ref nid);

        PromoteTrayIconIfUnset();
    }

    private void PromoteTrayIconIfUnset()
    {
        var exePath = Environment.ProcessPath;
        if (Win32Native.TryEnsureTrayIconPromoted(exePath))
            return;

        _ = Task.Run(async () =>
        {
            await Task.Delay(800);
            if (!_disposed)
                Win32Native.TryEnsureTrayIconPromoted(exePath);
        });
    }

    private Win32Native.NOTIFYICONDATAW BuildNid(uint flags) => new()
    {
        cbSize = (uint)Marshal.SizeOf<Win32Native.NOTIFYICONDATAW>(),
        hWnd = _source.Handle,
        uID = TrayIconId,
        uFlags = flags,
        szTip = "",
        szInfo = "",
        szInfoTitle = ""
    };

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Native.WM_TRAYICON)
        {
            int evt = (int)(lParam.ToInt64() & 0xFFFF);
            if (evt == Win32Native.NIN_SELECT || evt == Win32Native.NIN_KEYSELECT)
            {
                ToggleRequested?.Invoke();
                handled = true;
            }
            else if (evt == Win32Native.WM_CONTEXTMENU)
            {
                ShowContextMenu();
                handled = true;
            }
        }
        else if (msg == Win32Native.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            ToggleRequested?.Invoke();
            handled = true;
        }
        else if (msg == _taskbarCreatedMsg && _taskbarCreatedMsg != 0)
        {
            AddTrayIcon(_lastPercent == -999 ? null : _lastPercent, _lastSourceMode, _lastTooltip);
            handled = true;
        }
        else if (msg == Win32Native.WM_SETTINGCHANGE)
        {
            UpdateQuotaStatus(_lastPercent == -999 ? null : _lastPercent, _lastSourceMode, _lastTooltip);
            ThemeChanged?.Invoke();
        }

        return IntPtr.Zero;
    }

    private void ShowContextMenu()
    {
        IntPtr menu = Win32Native.CreatePopupMenu();
        if (menu == IntPtr.Zero) return;

        try
        {
            var settings = _getSettings();
            var lang = LocalizationService.NormalizeLanguage(settings.Language);
            var activeSource = LocalizationService.NormalizeTraySource(settings.TrayMetricSource);
            var activeWindow = LocalizationService.NormalizeTrayWindow(settings.TrayMetricWindow);

            Win32Native.AppendMenuW(menu, Win32Native.MF_STRING, (UIntPtr)MenuOpen, LocalizationService.T(lang, "tray.open"));
            Win32Native.AppendMenuW(menu, Win32Native.MF_STRING, (UIntPtr)MenuOpenDesktop, LocalizationService.T(lang, "tray.open_desktop"));
            Win32Native.AppendMenuW(menu, Win32Native.MF_STRING, (UIntPtr)MenuRefresh, LocalizationService.T(lang, "tray.refresh"));
            Win32Native.AppendMenuW(menu, Win32Native.MF_SEPARATOR, UIntPtr.Zero, null);

            IntPtr metricMenu = Win32Native.CreatePopupMenu();
            if (metricMenu != IntPtr.Zero)
            {
                Win32Native.AppendMenuW(metricMenu, RadioFlags(activeSource == LocalizationService.SourceAuto), (UIntPtr)MenuSourceAuto, LocalizationService.T(lang, "settings.tray_source_auto"));
                Win32Native.AppendMenuW(metricMenu, RadioFlags(activeSource == LocalizationService.SourceGemini), (UIntPtr)MenuSourceGemini, LocalizationService.T(lang, "settings.tray_source_gemini"));
                Win32Native.AppendMenuW(metricMenu, RadioFlags(activeSource == LocalizationService.SourceClaude), (UIntPtr)MenuSourceClaude, LocalizationService.T(lang, "settings.tray_source_claude"));
                Win32Native.AppendMenuW(metricMenu, Win32Native.MF_SEPARATOR, UIntPtr.Zero, null);
                Win32Native.AppendMenuW(metricMenu, RadioFlags(activeWindow == LocalizationService.WindowMin), (UIntPtr)MenuWindowMin, LocalizationService.T(lang, "settings.tray_window_min"));
                Win32Native.AppendMenuW(metricMenu, RadioFlags(activeWindow == LocalizationService.Window5h), (UIntPtr)MenuWindow5h, LocalizationService.T(lang, "settings.tray_window_5h"));
                Win32Native.AppendMenuW(metricMenu, RadioFlags(activeWindow == LocalizationService.WindowWeekly), (UIntPtr)MenuWindowWeekly, LocalizationService.T(lang, "settings.tray_window_weekly"));

                if (!Win32Native.AppendMenuW(menu, Win32Native.MF_POPUP, (UIntPtr)(ulong)metricMenu.ToInt64(), LocalizationService.T(lang, "tray.metric_menu")))
                    Win32Native.DestroyMenu(metricMenu);
            }

            IntPtr langMenu = Win32Native.CreatePopupMenu();
            if (langMenu != IntPtr.Zero)
            {
                Win32Native.AppendMenuW(langMenu, RadioFlags(lang == LocalizationService.LangHu), (UIntPtr)MenuLangHu, "Magyar");
                Win32Native.AppendMenuW(langMenu, RadioFlags(lang == LocalizationService.LangEn), (UIntPtr)MenuLangEn, "English");
                Win32Native.AppendMenuW(langMenu, RadioFlags(lang == LocalizationService.LangDe), (UIntPtr)MenuLangDe, "Deutsch");

                if (!Win32Native.AppendMenuW(menu, Win32Native.MF_POPUP, (UIntPtr)(ulong)langMenu.ToInt64(), LocalizationService.T(lang, "tray.language_menu")))
                    Win32Native.DestroyMenu(langMenu);
            }

            Win32Native.AppendMenuW(menu, Win32Native.MF_SEPARATOR, UIntPtr.Zero, null);

            uint startupFlags = Win32Native.MF_STRING | (_isStartupEnabled() ? Win32Native.MF_CHECKED : 0u);
            Win32Native.AppendMenuW(menu, startupFlags, (UIntPtr)MenuStartup, LocalizationService.T(lang, "tray.startup"));
            Win32Native.AppendMenuW(menu, Win32Native.MF_STRING, (UIntPtr)MenuDocs, LocalizationService.T(lang, "tray.docs"));
            Win32Native.AppendMenuW(menu, Win32Native.MF_SEPARATOR, UIntPtr.Zero, null);
            Win32Native.AppendMenuW(menu, Win32Native.MF_STRING, (UIntPtr)MenuExit, LocalizationService.T(lang, "tray.exit"));

            Win32Native.GetCursorPos(out var pt);
            Win32Native.SetForegroundWindow(_source.Handle);

            uint cmd = Win32Native.TrackPopupMenuEx(
                menu,
                Win32Native.TPM_RIGHTBUTTON | Win32Native.TPM_RETURNCMD | Win32Native.TPM_NONOTIFY | Win32Native.TPM_BOTTOMALIGN,
                pt.X,
                pt.Y,
                _source.Handle,
                IntPtr.Zero);

            Win32Native.PostMessageW(_source.Handle, 0, IntPtr.Zero, IntPtr.Zero);

            switch (cmd)
            {
                case MenuOpen: ToggleRequested?.Invoke(); break;
                case MenuOpenDesktop: OpenDesktopRequested?.Invoke(); break;
                case MenuRefresh: RefreshRequested?.Invoke(); break;
                case MenuStartup: ToggleStartupRequested?.Invoke(); break;
                case MenuDocs: OpenDocsRequested?.Invoke(); break;
                case MenuExit: ExitRequested?.Invoke(); break;
                case MenuSourceAuto: TrayMetricSourceSelected?.Invoke(LocalizationService.SourceAuto); break;
                case MenuSourceGemini: TrayMetricSourceSelected?.Invoke(LocalizationService.SourceGemini); break;
                case MenuSourceClaude: TrayMetricSourceSelected?.Invoke(LocalizationService.SourceClaude); break;
                case MenuWindowMin: TrayMetricWindowSelected?.Invoke(LocalizationService.WindowMin); break;
                case MenuWindow5h: TrayMetricWindowSelected?.Invoke(LocalizationService.Window5h); break;
                case MenuWindowWeekly: TrayMetricWindowSelected?.Invoke(LocalizationService.WindowWeekly); break;
                case MenuLangHu: LanguageSelected?.Invoke(LocalizationService.LangHu); break;
                case MenuLangEn: LanguageSelected?.Invoke(LocalizationService.LangEn); break;
                case MenuLangDe: LanguageSelected?.Invoke(LocalizationService.LangDe); break;
            }
        }
        finally
        {
            Win32Native.DestroyMenu(menu);
        }
    }

    private static uint RadioFlags(bool isChecked) =>
        Win32Native.MF_STRING | (isChecked ? Win32Native.MF_CHECKED | Win32Native.MF_RADIOCHECK : 0u);

    private static string TruncateTooltip(string text) =>
        text.Length > 126 ? text[..123] + "..." : text;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_hotkeyRegistered && _source.Handle != IntPtr.Zero)
        {
            Win32Native.UnregisterHotKey(_source.Handle, HotkeyId);
            _hotkeyRegistered = false;
        }

        if (_source.Handle != IntPtr.Zero)
        {
            var nid = BuildNid(0);
            Win32Native.Shell_NotifyIconW(Win32Native.NIM_DELETE, ref nid);
        }

        if (_currentIcon != IntPtr.Zero)
        {
            Win32Native.DestroyIcon(_currentIcon);
            _currentIcon = IntPtr.Zero;
        }

        _source.RemoveHook(WndProc);
        _source.Dispose();
    }
}
