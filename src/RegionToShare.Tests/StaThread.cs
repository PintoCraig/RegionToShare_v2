using System.Runtime.ExceptionServices;

namespace RegionToShare.Tests;

/// <summary>
/// Runs an action on a dedicated STA thread. HwndHost/FrameworkElement construction requires
/// an STA thread (enforced deep in WPF's static init chain), but xUnit runs tests on the
/// thread pool (MTA) by default - this bridges that gap for MagnifierHost's tests without
/// requiring any change to the production code.
/// </summary>
internal static class StaThread
{
    public static void Run(Action action)
    {
        ExceptionDispatchInfo? capturedException = null;

        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                capturedException = ExceptionDispatchInfo.Capture(ex);
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        capturedException?.Throw();
    }
}
