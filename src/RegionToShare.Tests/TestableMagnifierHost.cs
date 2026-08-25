using System.Runtime.InteropServices;
using RegionToShare.Interop;

namespace RegionToShare.Tests;

/// <summary>
/// Exposes MagnifierHost's protected HwndHost overrides for direct testing, without needing
/// a real native window tree - BuildWindowCore/DestroyWindowCore only call into the injected
/// IMagnificationApi fake, so no live HWND is actually required to exercise their logic.
/// </summary>
internal sealed class TestableMagnifierHost : MagnifierHost
{
    public TestableMagnifierHost(IMagnificationApi api) : base(framesPerSecond: 60, api)
    {
    }

    public HandleRef CallBuildWindowCore(HandleRef hwndParent) => BuildWindowCore(hwndParent);

    public void CallDestroyWindowCore(HandleRef hwnd) => DestroyWindowCore(hwnd);
}
