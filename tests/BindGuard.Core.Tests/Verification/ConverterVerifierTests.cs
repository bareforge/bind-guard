using BindGuard.Parsing;
using BindGuard.Tests.TestFixtures;
using BindGuard.Verification;

namespace BindGuard.Tests.Verification;

public class ConverterVerifierTests
{
    [Fact]
    public void VerifyConverter_ExistingConverter_ReturnsValid()
    {
        var resourceMap = XamlResourceMap.FromXaml(File.ReadAllText("TestFixtures/ConverterView.xaml"));
        var verifier = new ConverterVerifier(new[] { typeof(SampleBoolConverter).Assembly });
        var result = verifier.VerifyConverter("BoolConverter", resourceMap);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void VerifyConverter_MissingConverter_ReturnsInvalid()
    {
        var resourceMap = XamlResourceMap.FromXaml(File.ReadAllText("TestFixtures/ConverterView.xaml"));
        var verifier = new ConverterVerifier(new[] { typeof(SampleBoolConverter).Assembly });
        var result = verifier.VerifyConverter("MissingConverter", resourceMap);
        Assert.False(result.IsValid);
    }
}
