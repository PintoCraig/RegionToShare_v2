using RegionToShare.Interop;
using static RegionToShare.Interop.MagnificationNativeMethods;

namespace RegionToShare.Tests;

internal sealed class FakeMagnificationApi : IMagnificationApi
{
    public int MagInitializeCallCount { get; private set; }
    public int MagUninitializeCallCount { get; private set; }
    public int DestroyWindowCallCount { get; private set; }
    public int MagSetWindowTransformCallCount { get; private set; }
    public int MagSetWindowSourceCallCount { get; private set; }
    public int InvalidateWindowCallCount { get; private set; }
    public NativeMethods.RECT? LastSourceRect { get; private set; }
    public MAGTRANSFORM? LastTransform { get; private set; }

    public bool MagInitializeReturns { get; set; } = true;
    public bool CreateMagnifierWindowReturnsZero { get; set; }
    public bool MagSetWindowTransformReturns { get; set; } = true;

    public bool MagInitialize()
    {
        MagInitializeCallCount++;
        return MagInitializeReturns;
    }

    public bool MagUninitialize()
    {
        MagUninitializeCallCount++;
        return true;
    }

    public IntPtr CreateMagnifierWindow(IntPtr parentHwnd, int x, int y, int width, int height)
    {
        return CreateMagnifierWindowReturnsZero ? IntPtr.Zero : new IntPtr(0x1234);
    }

    public bool DestroyWindow(IntPtr hwnd)
    {
        DestroyWindowCallCount++;
        return true;
    }

    public bool MagSetWindowSource(IntPtr hwnd, NativeMethods.RECT sourceRect)
    {
        MagSetWindowSourceCallCount++;
        LastSourceRect = sourceRect;
        return true;
    }

    public bool MagSetWindowTransform(IntPtr hwnd, MAGTRANSFORM transform)
    {
        MagSetWindowTransformCallCount++;
        LastTransform = transform;
        return MagSetWindowTransformReturns;
    }

    public bool InvalidateWindow(IntPtr hwnd)
    {
        InvalidateWindowCallCount++;
        return true;
    }
}
