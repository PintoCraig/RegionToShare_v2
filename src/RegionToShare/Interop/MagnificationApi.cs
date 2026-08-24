using static RegionToShare.Interop.MagnificationNativeMethods;

namespace RegionToShare.Interop;

/// <summary>
/// Seam over the raw Magnification API P/Invoke calls, so <see cref="MagnifierHost"/>'s
/// lifecycle logic can be unit-tested against a fake without a live HWND.
/// </summary>
internal interface IMagnificationApi
{
    bool MagInitialize();

    bool MagUninitialize();

    /// <summary>
    /// Creates a child window of the "Magnifier" window class, parented to <paramref name="parentHwnd"/>.
    /// Returns <see cref="IntPtr.Zero"/> on failure.
    /// </summary>
    IntPtr CreateMagnifierWindow(IntPtr parentHwnd, int x, int y, int width, int height);

    bool DestroyWindow(IntPtr hwnd);

    bool MagSetWindowSource(IntPtr hwnd, NativeMethods.RECT sourceRect);

    bool MagSetWindowTransform(IntPtr hwnd, MAGTRANSFORM transform);
}

internal sealed class Win32MagnificationApi : IMagnificationApi
{
    public bool MagInitialize() => MagnificationNativeMethods.MagInitialize();

    public bool MagUninitialize() => MagnificationNativeMethods.MagUninitialize();

    public IntPtr CreateMagnifierWindow(IntPtr parentHwnd, int x, int y, int width, int height)
    {
        return MagnificationNativeMethods.CreateWindowEx(
            0, MagnifierWindowClassName, null,
            WS_CHILD | WS_VISIBLE,
            x, y, width, height,
            parentHwnd, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
    }

    public bool DestroyWindow(IntPtr hwnd) => MagnificationNativeMethods.DestroyWindow(hwnd);

    public bool MagSetWindowSource(IntPtr hwnd, NativeMethods.RECT sourceRect) =>
        MagnificationNativeMethods.MagSetWindowSource(hwnd, sourceRect);

    public bool MagSetWindowTransform(IntPtr hwnd, MAGTRANSFORM transform) =>
        MagnificationNativeMethods.MagSetWindowTransform(hwnd, ref transform);
}
