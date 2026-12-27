using System;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace PCL.Core.Utils.OS;

public static partial class WindowInterop
{
    // ReSharper disable InconsistentNaming UnusedMember.Local

    // DWM 外边缘结构定义
    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS { public int leftWidth, rightWidth, topHeight, bottomHeight; }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmIsCompositionEnabled([MarshalAs(UnmanagedType.Bool)] out bool pfEnabled);

    // Win32 矩形结构定义
    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left; public int top; public int right; public int bottom; }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    // MONITOR_DPI_TYPE enum
    private enum MONITOR_DPI_TYPE {
        MDT_EFFECTIVE_DPI = 0,
        MDT_ANGULAR_DPI = 1,
        MDT_RAW_DPI = 2,
        MDT_DEFAULT = MDT_EFFECTIVE_DPI
    }

    [LibraryImport("user32.dll")]
    private static partial IntPtr MonitorFromWindow(IntPtr hWnd, uint dwFlags);

    // Get the primary monitor handle
    private const int MONITOR_DEFAULTTOPRIMARY = 1;

    [LibraryImport("shcore.dll", EntryPoint = "GetDpiForMonitor")]
    private static partial int GetDpiForMonitor(
        IntPtr hMonitor,
        MONITOR_DPI_TYPE dpiType,
        out uint dpiX,
        out uint dpiY
    );

    // ReSharper enable InconsistentNaming UnusedMember.Local

    /// <summary>
    /// 检测 DWM 组合是否可用
    /// </summary>
    public static bool IsCompositionEnabled()
    {
        var hResult = DwmIsCompositionEnabled(out var enabled);
        return hResult != 0 ? throw new Win32Exception(hResult, "Failed to check DWM status") : enabled;
    }

    /// <summary>
    /// 设置 DWM 窗口边框到客户区域的扩展大小
    /// </summary>
    public static void ExtendFrameIntoClientArea(
        IntPtr hWnd, int marginLeft, int marginTop, int marginRight, int marginBottom)
    {
        MARGINS margins = new()
        {
            leftWidth = marginLeft,
            rightWidth = marginRight,
            topHeight = marginTop,
            bottomHeight = marginBottom
        };
        if (!IsCompositionEnabled()) return;
        var hResult = DwmExtendFrameIntoClientArea(hWnd, ref margins);
        if (hResult != 0) throw new Win32Exception(hResult, "Failed to extend frame into client area");
    }

    /// <summary>
    /// See <see cref="ExtendFrameIntoClientArea(IntPtr, int, int, int, int)"/>
    /// </summary>
    public static void ExtendFrameIntoClientArea(IntPtr hWnd, int margin)
        => ExtendFrameIntoClientArea(hWnd, margin, margin, margin, margin);

    // ---- Windows 11 系统背景材质 ----

    /// <summary>
    /// DWM 系统背景材质（DWMWA_SYSTEMBACKDROP_TYPE，Windows 11 22621 及以上）。
    /// </summary>
    public enum SystemBackdropType
    {
        None = 1,
        Mica = 2,
        Acrylic = 3,
        Tabbed = 4
    }

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

    /// <summary>
    /// 窗口圆角偏好（DWMWA_WINDOW_CORNER_PREFERENCE，Windows 11）。
    /// </summary>
    public enum WindowCornerPreference
    {
        Default = 0,
        DoNotRound = 1,
        Round = 2,
        RoundSmall = 3
    }

    /// <summary>
    /// 设置 DWM 窗口圆角偏好。<br/>
    /// 系统背景材质会铺满整个窗口矩形，不开启圆角时四角会是直角，透出材质。
    /// </summary>
    public static bool SetWindowCornerPreference(IntPtr hWnd, WindowCornerPreference preference)
    {
        if (hWnd == IntPtr.Zero) return false;
        try
        {
            var value = (int)preference;
            return DwmSetWindowAttribute(hWnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref value, sizeof(int)) == 0;
        }
        catch
        {
            return false;
        }
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static void SetWindowTransitionsDisabled(IntPtr hwnd, bool disabled)
    {
        const int transitionsForcedDisabledAttribute = 3;
        var value = disabled ? 1 : 0;
        DwmSetWindowAttribute(hwnd, transitionsForcedDisabledAttribute, ref value, sizeof(int));
    }

    /// <summary>
    /// 设置窗口的系统背景材质（Mica / Acrylic 等）。<br/>
    /// 仅 Windows 11 build 22621 及以上有效，系统不支持时返回 false。
    /// </summary>
    public static bool SetSystemBackdrop(IntPtr hWnd, SystemBackdropType type, bool darkMode)
    {
        if (hWnd == IntPtr.Zero) return false;
        try
        {
            // 明暗标记决定系统材质的色调
            var dark = darkMode ? 1 : 0;
            DwmSetWindowAttribute(hWnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
            if (Environment.OSVersion.Version.Build < 22621) return false;
            var value = (int)type;
            return DwmSetWindowAttribute(hWnd, DWMWA_SYSTEMBACKDROP_TYPE, ref value, sizeof(int)) == 0;
        }
        catch
        {
            return false;
        }
    }

    // ---- Windows 10 亚克力（SetWindowCompositionAttribute）----

    private const int WCA_ACCENT_POLICY = 19;
    private const int ACCENT_ENABLE_BLURBEHIND = 3;
    private const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public nuint SizeOfData;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    /// <summary>原生磨砂底材；着色在 WPF 中完成，避免系统亚克力叠加乳白色罩层。</summary>
    public static bool TrySetGlassBlur(IntPtr hwnd, bool enabled) => enabled
        ? TrySetAccent(hwnd, ACCENT_ENABLE_BLURBEHIND, 0, 0)
          || TrySetAccent(hwnd, ACCENT_ENABLE_ACRYLICBLURBEHIND, 2, 0x08FFFFFFu)
        : TrySetAccent(hwnd, 0, 0, 0);

    private static bool TrySetAccent(IntPtr hWnd, int state, int flags, uint tint)
    {
        if (hWnd == IntPtr.Zero || !OperatingSystem.IsWindowsVersionAtLeast(10)) return false;
        var accent = new AccentPolicy
        {
            AccentState = state,
            AccentFlags = flags,
            GradientColor = tint
        };
        var size = Marshal.SizeOf<AccentPolicy>();
        var ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(accent, ptr, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WCA_ACCENT_POLICY,
                Data = ptr,
                SizeOfData = (nuint)size
            };
            return SetWindowCompositionAttribute(hWnd, ref data) != 0;
        }
        catch
        {
            return false;
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    /// <summary>
    /// 获取 Win32 窗口矩形定义
    /// </summary>
    public static (int Left, int Top, int Right, int Bottom) GetWindowRectangle(IntPtr hWnd)
    {
        var hResult = GetWindowRect(hWnd, out var rect);
        return hResult ? (rect.left, rect.top, rect.right, rect.bottom)
            : throw new Win32Exception("Failed to get window rectangle");
    }

    /// <summary>
    /// 获取 Win32 窗口位置与大小
    /// </summary>
    public static (int X, int Y, int Width, int Height) ToWindowBounds(
        this (int Left, int Top, int Right, int Bottom) rect)
    {
        var (l, t, r, b) = rect;
        var x = l;
        var y = t;
        var width = r - l;
        var height = b - t;
        return (x, y, width, height);
    }

    /// <summary>
    /// 获取指定屏幕的系统 DPI
    /// </summary>
    /// <param name="hWnd">位于指定屏幕上的任意窗口句柄，默认指定主屏</param>
    public static int GetSystemDpi(IntPtr hWnd = 0) {
        // Get the monitor handle
        var hMonitor = MonitorFromWindow(hWnd, MONITOR_DEFAULTTOPRIMARY);
        // 0 is S_OK
        var hr = GetDpiForMonitor(hMonitor, MONITOR_DPI_TYPE.MDT_EFFECTIVE_DPI, out var dpiX, out _);
        if (hr == 0)
            return (int)dpiX;
        // fallback to default DPI (96)
        return 96;
    }
}
