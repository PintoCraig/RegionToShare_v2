using System.Windows;

namespace RegionToShare.Interop;

/// <summary>
/// The narrow contract MainWindow needs from whatever mirrors a screen region into the app -
/// today that's always <see cref="MagnifierHost"/>, but this seam is what would let a future
/// alternative backend (e.g. Windows.Graphics.Capture) be swapped in at the construction site
/// without touching every call site that positions or tears down the host.
///
/// Deliberately minimal: it only names the contract MagnifierHost already has, not a design
/// for a backend that doesn't exist yet. Windows.Graphics.Capture is a fundamentally
/// different (pull-based: receive frames, render them yourself) model than the Magnification
/// API's push-based one, so a real second implementation may still need adjustments here -
/// this establishes the seam, it doesn't promise a rewrite-free future.
/// </summary>
internal interface IScreenMirrorHost : IDisposable
{
    /// <summary>The element to place in the visual tree (e.g. RenderTargetHost.Content).</summary>
    FrameworkElement Element { get; }

    /// <summary>
    /// Sets the physical-pixel screen rect this host should mirror. Safe to call repeatedly
    /// and continuously during a live resize/move drag.
    /// </summary>
    void SetSourceRect(NativeMethods.RECT sourceRect);
}
