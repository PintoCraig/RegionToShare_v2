using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using static RegionToShare.Interop.MagnificationNativeMethods;

namespace RegionToShare.Interop;

/// <summary>
/// Hosts a native Magnification API child window ("Magnifier" window class) inside WPF via
/// <see cref="HwndHost"/>. DWM composites the magnified source region directly into this
/// window's own surface - there is no per-frame capture/redraw loop here at all, unlike the
/// GDI+ CopyFromScreen approach it replaces.
///
/// Deliberately does not call MagShowSystemCursor: the spike that validated this approach
/// showed the cursor already mirrors correctly without it, and MagShowSystemCursor is a
/// process-wide toggle (hides the cursor across the whole desktop, not just this window) -
/// wrong tool for a windowed magnifier showing only a small region.
/// </summary>
// Not sealed: RegionToShare.Tests derives a small TestableMagnifierHost from this to expose
// the protected HwndHost overrides for direct testing (see TestableMagnifierHost.cs).
internal class MagnifierHost : HwndHost, IScreenMirrorHost
{
    private readonly IMagnificationApi _api;

    // HwndHost already is a FrameworkElement and already implements IDisposable (inherited),
    // satisfying the rest of IScreenMirrorHost with no extra code.
    public FrameworkElement Element => this;

    private IntPtr _magnifierHwnd;
    private bool _magInitialized;

    public MagnifierHost() : this(new Win32MagnificationApi())
    {
    }

    internal MagnifierHost(IMagnificationApi api)
    {
        _api = api;
    }

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        if (!_api.MagInitialize())
            throw new InvalidOperationException($"{nameof(IMagnificationApi.MagInitialize)} failed: Win32 error {Marshal.GetLastWin32Error()}");

        _magInitialized = true;

        try
        {
            // Sized 1x1 here; WPF's HwndHost keeps this window positioned/sized to match its
            // WPF-arranged bounds automatically (DPI-correct, given PerMonitorV2) - no manual
            // SetWindowPos/sizing code needed on our side.
            _magnifierHwnd = _api.CreateMagnifierWindow(hwndParent.Handle, 0, 0, 1, 1);

            if (_magnifierHwnd == IntPtr.Zero)
                throw new InvalidOperationException($"{nameof(IMagnificationApi.CreateMagnifierWindow)} failed: Win32 error {Marshal.GetLastWin32Error()}");

            if (!_api.MagSetWindowTransform(_magnifierHwnd, MAGTRANSFORM.Identity))
                throw new InvalidOperationException($"{nameof(IMagnificationApi.MagSetWindowTransform)} failed: Win32 error {Marshal.GetLastWin32Error()}");

            return new HandleRef(this, _magnifierHwnd);
        }
        catch
        {
            TearDown();
            throw;
        }
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        TearDown();
    }

    private void TearDown()
    {
        if (_magnifierHwnd != IntPtr.Zero)
        {
            _api.DestroyWindow(_magnifierHwnd);
            _magnifierHwnd = IntPtr.Zero;
        }

        if (_magInitialized)
        {
            _api.MagUninitialize();
            _magInitialized = false;
        }
    }

    /// <summary>
    /// Sets the physical-pixel screen rect this window should mirror. Safe to call repeatedly
    /// and continuously during a live resize/move drag - MagSetWindowSource is cheap, and
    /// there's no frame-rate concept to throttle against.
    /// </summary>
    public void SetSourceRect(NativeMethods.RECT sourceRect)
    {
        if (_magnifierHwnd == IntPtr.Zero)
            return;

        _api.MagSetWindowSource(_magnifierHwnd, sourceRect);
    }
}
