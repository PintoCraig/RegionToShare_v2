using System.Runtime.InteropServices;
using Xunit;
using static RegionToShare.Interop.MagnificationNativeMethods;

namespace RegionToShare.Tests;

// HwndHost/FrameworkElement construction requires an STA thread (enforced by WPF itself),
// so every test body here runs via StaThread.Run rather than directly on xUnit's thread pool.
public class MagnifierHostLifecycleTests
{
    private static readonly HandleRef DummyParent = new(null, new IntPtr(1));

    [Fact]
    public void BuildThenDestroy_PairsInitAndUninitExactlyOnce()
    {
        StaThread.Run(() =>
        {
            var api = new FakeMagnificationApi();
            var host = new TestableMagnifierHost(api);

            var handle = host.CallBuildWindowCore(DummyParent);
            host.CallDestroyWindowCore(handle);

            Assert.Equal(1, api.MagInitializeCallCount);
            Assert.Equal(1, api.MagUninitializeCallCount);
            Assert.Equal(1, api.DestroyWindowCallCount);
        });
    }

    [Fact]
    public void FailureCreatingWindow_StillUninitializes_NoLeakedMagInitialize()
    {
        StaThread.Run(() =>
        {
            var api = new FakeMagnificationApi { CreateMagnifierWindowReturnsZero = true };
            var host = new TestableMagnifierHost(api);

            Assert.Throws<InvalidOperationException>(() => host.CallBuildWindowCore(DummyParent));

            Assert.Equal(1, api.MagInitializeCallCount);
            Assert.Equal(1, api.MagUninitializeCallCount);
        });
    }

    [Fact]
    public void FailureApplyingTransform_StillTearsDownWindowAndUninitializes()
    {
        StaThread.Run(() =>
        {
            var api = new FakeMagnificationApi { MagSetWindowTransformReturns = false };
            var host = new TestableMagnifierHost(api);

            Assert.Throws<InvalidOperationException>(() => host.CallBuildWindowCore(DummyParent));

            Assert.Equal(1, api.MagInitializeCallCount);
            Assert.Equal(1, api.MagUninitializeCallCount);
            Assert.Equal(1, api.DestroyWindowCallCount);
        });
    }

    [Fact]
    public void Build_AppliesIdentityTransform_ExactlyOnce()
    {
        // Regression test against the known sibling-project pitfall: MagSetWindowTransform
        // declared but never actually applied. Here it must be called with a real value.
        StaThread.Run(() =>
        {
            var api = new FakeMagnificationApi();
            var host = new TestableMagnifierHost(api);

            host.CallBuildWindowCore(DummyParent);

            Assert.Equal(1, api.MagSetWindowTransformCallCount);
            Assert.Equal(MAGTRANSFORM.Identity, api.LastTransform);
        });
    }

    [Fact]
    public void SetSourceRect_BeforeBuild_DoesNotThrowOrCallApi()
    {
        StaThread.Run(() =>
        {
            var api = new FakeMagnificationApi();
            var host = new TestableMagnifierHost(api);

            host.SetSourceRect(new NativeMethods.RECT { Left = 0, Top = 0, Right = 100, Bottom = 100 });

            Assert.Equal(0, api.MagSetWindowSourceCallCount);
            Assert.Equal(0, api.InvalidateWindowCallCount);
        });
    }

    [Fact]
    public void SetSourceRect_AfterBuild_ForwardsToMagSetWindowSourceAndInvalidatesWindow()
    {
        StaThread.Run(() =>
        {
            var api = new FakeMagnificationApi();
            var host = new TestableMagnifierHost(api);
            host.CallBuildWindowCore(DummyParent);

            var rect = new NativeMethods.RECT { Left = 10, Top = 20, Right = 110, Bottom = 220 };
            host.SetSourceRect(rect);

            Assert.Equal(1, api.MagSetWindowSourceCallCount);
            Assert.Equal(1, api.InvalidateWindowCallCount);
            Assert.Equal(rect.Left, api.LastSourceRect!.Value.Left);
            Assert.Equal(rect.Top, api.LastSourceRect!.Value.Top);
            Assert.Equal(rect.Right, api.LastSourceRect!.Value.Right);
            Assert.Equal(rect.Bottom, api.LastSourceRect!.Value.Bottom);
        });
    }

    [Fact]
    public void SetSourceRect_CalledRepeatedly_ForwardsEveryCall()
    {
        // Mirrors how MainWindow.UpdateSizeAndPos() will call this continuously during a
        // live resize/move drag - confirms there's no throttling/debouncing here that would
        // cause the sibling project's "resize-in-progress not mirrored" pitfall.
        StaThread.Run(() =>
        {
            var api = new FakeMagnificationApi();
            var host = new TestableMagnifierHost(api);
            host.CallBuildWindowCore(DummyParent);

            for (var i = 0; i < 5; i++)
            {
                host.SetSourceRect(new NativeMethods.RECT { Left = i, Top = i, Right = i + 100, Bottom = i + 100 });
            }

            Assert.Equal(5, api.MagSetWindowSourceCallCount);
            Assert.Equal(5, api.InvalidateWindowCallCount);
        });
    }
}
