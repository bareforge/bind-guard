using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Threading;

namespace BindGuard.Wpf.Runtime;

public static class StaThreadRunner
{
    private static readonly object AppLock = new();

    /// <summary>STAスレッド上でアクションを実行する</summary>
    public static T Run<T>(Func<T> action)
    {
        T result = default!;
        ExceptionDispatchInfo? capturedException = null;

        var thread = new Thread(() =>
        {
            try
            {
                EnsureWpfApplication();

                result = action();
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
            catch (Exception ex)
            {
                capturedException = ExceptionDispatchInfo.Capture(ex);
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        capturedException?.Throw();

        return result;
    }

    /// <summary>STAスレッド上でアクションを実行する（戻り値なし）</summary>
    public static void Run(Action action) => Run<object?>(() => { action(); return null; });

    private static bool _appCreated;

    private static void EnsureWpfApplication()
    {
        if (_appCreated || Application.Current is not null) return;
        lock (AppLock)
        {
            if (_appCreated || Application.Current is not null) return;
            try
            {
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                _appCreated = true;
            }
            catch (InvalidOperationException)
            {
                // Already created in another thread
                _appCreated = true;
            }
        }
    }
}
