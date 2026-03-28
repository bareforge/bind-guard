using System.Windows;
using System.Windows.Threading;

namespace Pane.Wpf.Runtime;

public static class StaThreadRunner
{
    /// <summary>STAスレッド上でアクションを実行する</summary>
    public static T Run<T>(Func<T> action)
    {
        T result = default!;
        Exception? exception = null;

        var thread = new Thread(() =>
        {
            try
            {
                if (Application.Current is null)
                    new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

                result = action();
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
            catch (Exception ex)
            {
                exception = ex;
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (exception is not null)
            throw new AggregateException(exception);

        return result;
    }

    /// <summary>STAスレッド上でアクションを実行する（戻り値なし）</summary>
    public static void Run(Action action) => Run<object?>(() => { action(); return null; });
}
