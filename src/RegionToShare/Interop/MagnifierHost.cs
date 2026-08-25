using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using static RegionToShare.Interop.MagnificationNativeMethods;

namespace RegionToShare.Interop;

/// <summary>
/// Hosts a native Magnification API child window ("Magnifier" window class) inside WPF via
/// <see cref="HwndHost"/>. DWM composites the magnified source region directly into this
/// window's own surface - there is no bitmap capture/conversion loop here at all, unlike the
/// GDI+ CopyFromScreen approach it replaces.
///
/// Runs a lightweight periodic refresh (re-assert MagSetWindowSource + InvalidateRect) while
/// active, at the rate given by <c>framesPerSecond</c> - confirmed necessary by testing:
/// MagSetWindowSource alone only reliably refreshes when WE move/resize the source rect, not
/// when the source region's own content changes on its own (a video, a tab switch, text
/// being highlighted). 
/// Still far cheaper than the CopyFromScreen loop it replaces: no bitmap allocation, no pixel conversion, 
/// just two lightweight Win32 calls per tick - unlike the old FPS setting, this rate has no real
/// quality/CPU tradeoff at any of the supported values, but is exposed as a setting anyway
/// so it's already wired up for when a future capture backend (e.g. Windows.Graphics.Capture)
/// might actually need one.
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
    private readonly TimeSpan _refreshInterval;

    // HwndHost already is a FrameworkElement and already implements IDisposable (inherited),
    // satisfying the rest of IScreenMirrorHost with no extra code.
    public FrameworkElement Element => this;

    private IntPtr _magnifierHwnd;
    private bool _magInitialized;
    private NativeMethods.RECT _lastSourceRect;
    private DispatcherTimer? _refreshTimer;

    public MagnifierHost(int framesPerSecond) : this(framesPerSecond, new Win32MagnificationApi())
    {
    }

    internal MagnifierHost(int framesPerSecond, IMagnificationApi api)
    {
        _api = api;
        _refreshInterval = TimeSpan.FromSeconds(1.0 / framesPerSecond);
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

            _refreshTimer = new DispatcherTimer(_refreshInterval, DispatcherPriority.Render, (_, _) => RefreshSource(), Dispatcher);
            _refreshTimer.Start();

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
        _refreshTimer?.Stop();
        _refreshTimer = null;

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
    /// Sets the physical-pixel screen rect this window should mirror, and refreshes
    /// immediately. Safe to call repeatedly and continuously during a live resize/move drag -
    /// MagSetWindowSource is cheap, and this is independent of the periodic refresh timer's
    /// own rate.
    /// </summary>
    public void SetSourceRect(NativeMethods.RECT sourceRect)
    {
        _lastSourceRect = sourceRect;
        RefreshSource();
    }

    private void RefreshSource()
    {
        if (_magnifierHwnd == IntPtr.Zero)
            return;

        _api.MagSetWindowSource(_magnifierHwnd, _lastSourceRect);
        _api.InvalidateWindow(_magnifierHwnd);
    }
}
