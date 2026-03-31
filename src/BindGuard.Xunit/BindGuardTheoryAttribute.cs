using Xunit;
using Xunit.Sdk;

namespace BindGuard.Xunit;

[XunitTestCaseDiscoverer("BindGuard.Xunit.Internal.BindGuardTheoryDiscoverer", "BindGuard.Xunit")]
[AttributeUsage(AttributeTargets.Method)]
public class BindGuardTheoryAttribute : TheoryAttribute { }
