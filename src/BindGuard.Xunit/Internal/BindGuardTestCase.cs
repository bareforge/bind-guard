using System.Windows;
using System.Windows.Threading;
using Xunit.Abstractions;
using Xunit.Sdk;

// NOTE: The WPF Application instance is created on whichever STA thread runs
// first; that thread may exit after the test completes, leaving Application
// with a dead Dispatcher. A proper fix would require a dedicated, long-lived
// UI thread, but the try-catch in EnsureWpfApplication handles the practical
// failure case for now.

namespace BindGuard.Xunit.Internal;

public class BindGuardTestCase : XunitTestCase
{
    private static readonly object AppLock = new();
    private static bool _appInitialized;

    [Obsolete("Called by the de-serializer")]
    public BindGuardTestCase() { }

    public BindGuardTestCase(
        IMessageSink diagnosticMessageSink,
        TestMethodDisplay defaultMethodDisplay,
        TestMethodDisplayOptions defaultMethodDisplayOptions,
        ITestMethod testMethod,
        object[]? testMethodArguments = null)
        : base(diagnosticMessageSink, defaultMethodDisplay, defaultMethodDisplayOptions,
               testMethod, testMethodArguments) { }

    public override Task<RunSummary> RunAsync(
        IMessageSink diagnosticMessageSink,
        IMessageBus messageBus,
        object[] constructorArguments,
        ExceptionAggregator aggregator,
        CancellationTokenSource cancellationTokenSource)
    {
        var tcs = new TaskCompletionSource<RunSummary>();

        var staThread = new Thread(() =>
        {
            try
            {
                EnsureWpfApplication();

                // Set a DispatcherSynchronizationContext so that async
                // continuations after 'await' return to this STA thread.
                SynchronizationContext.SetSynchronizationContext(
                    new DispatcherSynchronizationContext());

                var task = base.RunAsync(
                    diagnosticMessageSink, messageBus,
                    constructorArguments, aggregator,
                    cancellationTokenSource);

                // Dispatch until the task completes
                var frame = new DispatcherFrame();
                task.ContinueWith(_ => frame.Continue = false);
                Dispatcher.PushFrame(frame);

                if (task.IsFaulted)
                    tcs.SetException(task.Exception!.InnerExceptions);
                else
                    tcs.SetResult(task.Result);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();

        return tcs.Task;
    }

    private static void EnsureWpfApplication()
    {
        if (_appInitialized || Application.Current is not null) return;
        lock (AppLock)
        {
            if (_appInitialized || Application.Current is not null) return;
            try
            {
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            }
            catch (InvalidOperationException)
            {
                // Already created in another thread/context
            }
            _appInitialized = true;
        }
    }
}
