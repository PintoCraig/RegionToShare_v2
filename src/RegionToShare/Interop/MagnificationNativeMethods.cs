// ReSharper disable InconsistentNaming
// ReSharper disable IdentifierTypo

using System.Runtime.InteropServices;

namespace RegionToShare.Interop;

/// <summary>
/// P/Invoke surface for the Windows Magnification API (magnification.dll), written fresh
/// against Microsoft's public Magnification API reference documentation
/// (https://learn.microsoft.com/windows/win32/api/magnification/). Deliberately minimal -
/// only what MagnifierHost actually uses. If these hand-written bindings prove error-prone,
/// the documented fallback is Microsoft.Windows.CsWin32 (source-generated, MIT-licensed).
/// </summary>
internal static class MagnificationNativeMethods
{
    /// <summary>
    /// Window class name for a magnifier control, registered by <see cref="MagInitialize"/>.
    /// </summary>
    public const string MagnifierWindowClassName = "Magnifier";

    public const int WS_CHILD = 0x40000000;
    public const int WS_VISIBLE = 0x10000000;

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagInitialize();

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagUninitialize();

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagSetWindowSource(IntPtr hwnd, NativeMethods.RECT rect);

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagSetWindowTransform(IntPtr hwnd, ref MAGTRANSFORM transform);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern IntPtr CreateWindowEx(int dwExStyle, string lpClassName, string? lpWindowName, int dwStyle,
        int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DestroyWindow(IntPtr hWnd);

    /// <summary>
    /// Forces the whole client area to repaint. Passing null for lpRect invalidates the
    /// entire window. See MagnifierHost's periodic refresh for why this is needed.
    /// </summary>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, [MarshalAs(UnmanagedType.Bool)] bool bErase);

    /// <summary>
    /// A 3x3 magnification transformation matrix, as used by <see cref="MagSetWindowTransform"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MAGTRANSFORM
    {
        public float M11, M12, M13;
        public float M21, M22, M23;
        public float M31, M32, M33;

        public static MAGTRANSFORM Identity => new()
        {
            M11 = 1f,
            M22 = 1f,
            M33 = 1f
        };
    }
}
