using Xunit;
using Xunit.Sdk;

namespace BindGuard.Xunit;

/// <summary>
/// WPF STAスレッドで実行されるFactテスト。
/// Mode 2（BindGuardRuntime.Evaluate）を使うテストに必要。
/// </summary>
[XunitTestCaseDiscoverer("BindGuard.Xunit.Internal.BindGuardFactDiscoverer", "BindGuard.Xunit")]
[AttributeUsage(AttributeTargets.Method)]
public class BindGuardFactAttribute : FactAttribute { }
