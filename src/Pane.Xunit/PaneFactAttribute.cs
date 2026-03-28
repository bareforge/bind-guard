using Xunit;
using Xunit.Sdk;

namespace Pane.Xunit;

/// <summary>
/// WPF STAスレッドで実行されるFactテスト。
/// Mode 2（PaneRuntime.Evaluate）を使うテストに必要。
/// </summary>
[XunitTestCaseDiscoverer("Pane.Xunit.Internal.PaneFactDiscoverer", "Pane.Xunit")]
[AttributeUsage(AttributeTargets.Method)]
public class PaneFactAttribute : FactAttribute { }
