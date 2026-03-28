using Xunit;
using Xunit.Sdk;

namespace Pane.Xunit;

[XunitTestCaseDiscoverer("Pane.Xunit.Internal.PaneTheoryDiscoverer", "Pane.Xunit")]
[AttributeUsage(AttributeTargets.Method)]
public class PaneTheoryAttribute : TheoryAttribute { }
