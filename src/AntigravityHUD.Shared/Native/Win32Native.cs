using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace AntigravityHUD.Shared.Native;

public static class Win32Native
{
    // Window messages
    public const int WM_DESTROY = 0x0002;
    public const int WM_CLOSE = 0x0010;
    public const int WM_SETTINGCHANGE = 0x001A;
    public const int WM_CONTEXTMENU = 0x007B;
    public const int WM_LBUTTONUP = 0x0202;
    public const int WM_RBUTTONUP = 0x0205;
    public const int WM_HOTKEY = 0x0312;
    public const int WM_USER = 0x0400;
    public const int WM_TRAYICON = WM_USER + 0x101;

    // NotifyIcon notifications
    public const int NIN_SELECT = WM_USER + 0;
    public const int NIN_KEYSELECT = WM_USER + 1;

    // NotifyIcon actions & flags
    public const uint NIM_ADD = 0x00000000;
    public const uint NIM_MODIFY = 0x00000001;
    public const uint NIM_DELETE = 0x00000002;
    public const uint NIM_SETVERSION = 0x00000004;
    public const uint NOTIFYICON_VERSION_4 = 4;

    public const uint NIF_MESSAGE = 0x00000001;
    public const uint NIF_ICON = 0x00000002;
    public const uint NIF_TIP = 0x00000004;
    public const uint NIF_SHOWTIP = 0x00000080;

    // Menu flags
    public const uint MF_STRING = 0x00000000;
    public const uint MF_CHECKED = 0x00000008;
    public const uint MF_POPUP = 0x00000010;
    public const uint MF_RADIOCHECK = 0x00000200;
    public const uint MF_SEPARATOR = 0x00000800;
    public const uint TPM_RIGHTBUTTON = 0x0002;
    public const uint TPM_RETURNCMD = 0x0100;
    public const uint TPM_NONOTIFY = 0x0080;
    public const uint TPM_BOTTOMALIGN = 0x0020;

    // Extended window styles
    public const int GWL_EXSTYLE = -20;
    public const long WS_EX_TOOLWINDOW = 0x00000080L;

    // DWM attributes
    public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    public const int DWMWA_BORDER_COLOR = 34;
    public const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

    public const int DWMWCP_ROUND = 2;
    public const int DWMSBT_MAINWINDOW = 2;       // Mica
    public const int DWMSBT_TRANSIENTWINDOW = 3;  // Acrylic

    // Hotkey modifiers
    public const uint MOD_ALT = 0x0001;
    public const uint MOD_WIN = 0x0008;
    public const uint MOD_NOREPEAT = 0x4000;
    public const uint VK_A = 0x41;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ICONINFO
    {
        public bool fIcon;
        public int xHotspot;
        public int yHotspot;
        public IntPtr hbmMask;
        public IntPtr hbmColor;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern uint RegisterWindowMessageW(string lpString);

    [DllImport("user32.dll")]
    public static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool AppendMenuW(IntPtr hMenu, uint uFlags, UIntPtr uIDNewItem, string? lpNewItem);

    [DllImport("user32.dll")]
    public static extern uint TrackPopupMenuEx(IntPtr hMenu, uint uFlags, int x, int y, IntPtr hwnd, IntPtr lptpm);

    [DllImport("user32.dll")]
    public static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool PostMessageW(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    public static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll")]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER pbmi, uint usage, out IntPtr ppvBits, IntPtr hSection, uint offset);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateBitmap(int nWidth, int nHeight, uint cPlanes, uint cBitsPerPel, IntPtr lpvBits);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("user32.dll")]
    private static extern IntPtr CreateIconIndirect(ref ICONINFO piconinfo);

    [DllImport("psapi.dll")]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    public static void HideFromAltTab(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        long exStyle = GetWindowLongPtr64(hwnd, GWL_EXSTYLE).ToInt64();
        exStyle |= WS_EX_TOOLWINDOW;
        SetWindowLongPtr64(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));
    }

    public static void ApplyFluentBackdrop(IntPtr hwnd, bool isDark)
    {
        if (hwnd == IntPtr.Zero) return;

        int darkMode = isDark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

        int cornerPref = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

        // Subtle border matching Win11 flyout style (COLORREF 0x00BBGGRR)
        int borderColor = isDark ? 0x0046464C : 0x00D6D6DC;
        DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));

        // Acrylic backdrop with Mica fallback
        int backdrop = DWMSBT_TRANSIENTWINDOW;
        int hr = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
        if (hr != 0)
        {
            backdrop = DWMSBT_MAINWINDOW;
            DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
        }
    }

    public static void TrimMemory()
    {
        try
        {
            GC.Collect(1, GCCollectionMode.Optimized, blocking: false);
            using var proc = System.Diagnostics.Process.GetCurrentProcess();
            EmptyWorkingSet(proc.Handle);
        }
        catch
        {
            // Non-fatal
        }
    }

    public static bool IsAppsDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            if (val is int i) return i == 0;
        }
        catch { }
        return true;
    }

    public static bool IsTaskbarDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("SystemUsesLightTheme");
            if (val is int i) return i == 0;
        }
        catch { }
        return true;
    }

    public static bool TryEnsureTrayIconPromoted(string? exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath))
            return false;

        try
        {
            var normalized = Path.GetFullPath(exePath);
            using var root = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings", writable: false);
            if (root is null)
                return false;

            foreach (var subKeyName in root.GetSubKeyNames())
            {
                using var subKey = root.OpenSubKey(subKeyName, writable: false);
                if (subKey?.GetValue("ExecutablePath") is not string pathVal || string.IsNullOrWhiteSpace(pathVal))
                    continue;

                string candidate;
                try { candidate = Path.GetFullPath(pathVal); }
                catch { continue; }

                if (!string.Equals(candidate, normalized, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (subKey.GetValue("IsPromoted") is null)
                {
                    using var writable = root.OpenSubKey(subKeyName, writable: true);
                    writable?.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                }

                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Creates a crisp 32x32 anti-aliased quota ring icon with zero System.Drawing dependencies.
    /// Center dot color encodes the active metric source (Gemini=blue, Claude=orange, Auto=neutral).
    /// Caller must destroy the returned HICON via DestroyIcon when no longer needed.
    /// </summary>
    public static IntPtr CreateQuotaIcon(int? lowestPercent, bool isDarkTaskbar, string sourceMode = "Auto")
    {
        const int size = 32;
        var pixels = new byte[size * size * 4]; // BGRA premultiplied

        // Determine ring accent color
        byte ar, ag, ab;
        double fraction;
        if (!lowestPercent.HasValue)
        {
            ar = 0x3B; ag = 0x82; ab = 0xF6; // Blue (loading/unknown)
            fraction = 1.0;
        }
        else if (lowestPercent.Value >= 50)
        {
            ar = 0x22; ag = 0xC5; ab = 0x5E; // Emerald
            fraction = Math.Clamp(lowestPercent.Value / 100.0, 0.04, 1.0);
        }
        else if (lowestPercent.Value >= 20)
        {
            ar = 0xF5; ag = 0x9E; ab = 0x0B; // Amber
            fraction = Math.Clamp(lowestPercent.Value / 100.0, 0.04, 1.0);
        }
        else
        {
            ar = 0xEF; ag = 0x44; ab = 0x44; // Red
            fraction = Math.Clamp(lowestPercent.Value / 100.0, 0.04, 1.0);
        }

        // Background ring track color
        byte tr = isDarkTaskbar ? (byte)0xFF : (byte)0x18;
        byte tg = isDarkTaskbar ? (byte)0xFF : (byte)0x18;
        byte tb = isDarkTaskbar ? (byte)0xFF : (byte)0x1B;
        double trackBaseAlpha = isDarkTaskbar ? 0.24 : 0.20;

        // Source-encoded center dot color
        byte cr, cg, cb;
        if (string.Equals(sourceMode, "Gemini", StringComparison.OrdinalIgnoreCase))
        {
            cr = isDarkTaskbar ? (byte)0x38 : (byte)0x25;
            cg = isDarkTaskbar ? (byte)0xBD : (byte)0x63;
            cb = isDarkTaskbar ? (byte)0xF8 : (byte)0xEB;
        }
        else if (string.Equals(sourceMode, "Claude", StringComparison.OrdinalIgnoreCase))
        {
            cr = isDarkTaskbar ? (byte)0xF9 : (byte)0xEA;
            cg = isDarkTaskbar ? (byte)0x73 : (byte)0x58;
            cb = isDarkTaskbar ? (byte)0x16 : (byte)0x0C;
        }
        else
        {
            cr = isDarkTaskbar ? (byte)0xF4 : (byte)0x27;
            cg = isDarkTaskbar ? (byte)0xF4 : (byte)0x27;
            cb = isDarkTaskbar ? (byte)0xF5 : (byte)0x2A;
        }

        const double cx = (size - 1) / 2.0;
        const double cy = (size - 1) / 2.0;
        const double outerR = 13.8;
        const double innerR = 8.4;
        const double dotR = 4.3;
        const double maxAngle = Math.PI * 2.0;
        double sweep = fraction * maxAngle;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 4x4 supersampling for razor-sharp anti-aliasing on Win11 taskbar
                double sumA = 0, sumR = 0, sumG = 0, sumB = 0;
                for (int sy = 0; sy < 4; sy++)
                {
                    double py = y + (sy + 0.5) / 4.0 - 0.5;
                    double dy = py - cy;
                    for (int sx = 0; sx < 4; sx++)
                    {
                        double px = x + (sx + 0.5) / 4.0 - 0.5;
                        double dx = px - cx;
                        double dist = Math.Sqrt(dx * dx + dy * dy);

                        double a = 0, r = 0, g = 0, b = 0;

                        if (dist >= innerR && dist <= outerR)
                        {
                            // Clockwise angle starting from 12 o'clock (-pi/2)
                            double ang = Math.Atan2(dy, dx) + Math.PI / 2.0;
                            if (ang < 0) ang += maxAngle;

                            if (ang <= sweep)
                            {
                                a = 1.0;
                                r = ar; g = ag; b = ab;
                            }
                            else
                            {
                                a = trackBaseAlpha;
                                r = tr; g = tg; b = tb;
                            }
                        }
                        else if (dist <= dotR)
                        {
                            a = 0.92;
                            r = cr; g = cg; b = cb;
                        }

                        sumA += a;
                        sumR += r * a;
                        sumG += g * a;
                        sumB += b * a;
                    }
                }

                const double inv = 1.0 / 16.0;
                double finalA = Math.Clamp(sumA * inv, 0, 1);
                byte outA = (byte)Math.Round(finalA * 255.0);
                byte outR = (byte)Math.Clamp(Math.Round(sumR * inv), 0, 255);
                byte outG = (byte)Math.Clamp(Math.Round(sumG * inv), 0, 255);
                byte outB = (byte)Math.Clamp(Math.Round(sumB * inv), 0, 255);

                // Top-down DIB (negative biHeight)
                int idx = (y * size + x) * 4;
                pixels[idx + 0] = outB;
                pixels[idx + 1] = outG;
                pixels[idx + 2] = outR;
                pixels[idx + 3] = outA;
            }
        }

        var bmi = new BITMAPINFOHEADER
        {
            biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(),
            biWidth = size,
            biHeight = -size, // top-down
            biPlanes = 1,
            biBitCount = 32,
            biCompression = 0, // BI_RGB
            biSizeImage = (uint)pixels.Length
        };

        IntPtr hColor = CreateDIBSection(IntPtr.Zero, ref bmi, 0, out IntPtr pBits, IntPtr.Zero, 0);
        if (hColor == IntPtr.Zero) return IntPtr.Zero;

        Marshal.Copy(pixels, 0, pBits, pixels.Length);
        IntPtr hMask = CreateBitmap(size, size, 1, 1, IntPtr.Zero);
        if (hMask == IntPtr.Zero)
        {
            DeleteObject(hColor);
            return IntPtr.Zero;
        }

        var iconInfo = new ICONINFO
        {
            fIcon = true,
            hbmMask = hMask,
            hbmColor = hColor
        };

        IntPtr hIcon = CreateIconIndirect(ref iconInfo);
        DeleteObject(hColor);
        DeleteObject(hMask);
        return hIcon;
    }
}
