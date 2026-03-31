using BindGuard.Parsing;
using BindGuard.Tests.TestFixtures;
using BindGuard.Verification;

namespace BindGuard.Tests.Verification;

public class ReflectionTypeResolverTests
{
    [Fact]
    public void HasProperty_ValidProperty_ReturnsTrue()
    {
        var resolver = new ReflectionTypeResolver(typeof(SimpleViewModel));
        Assert.True(resolver.HasProperty("Name"));
    }

    [Fact]
    public void HasProperty_InvalidProperty_ReturnsFalse()
    {
        var resolver = new ReflectionTypeResolver(typeof(SimpleViewModel));
        Assert.False(resolver.HasProperty("NonExistent"));
    }

    [Fact]
    public void HasCommand_ValidCommand_ReturnsTrue()
    {
        var resolver = new ReflectionTypeResolver(typeof(SimpleViewModel));
        Assert.True(resolver.HasCommand("SaveCommand"));
    }

    [Fact]
    public void HasCommand_InvalidCommand_ReturnsFalse()
    {
        var resolver = new ReflectionTypeResolver(typeof(SimpleViewModel));
        Assert.False(resolver.HasCommand("DeleteCommand"));
    }

    [Fact]
    public void HasConverter_ValidConverter_ReturnsTrue()
    {
        var resourceMap = XamlResourceMap.FromXaml(
            File.ReadAllText("TestFixtures/ConverterView.xaml"));
        var resolver = new ReflectionTypeResolver(
            typeof(SimpleViewModel),
            converterAssemblies: new[] { typeof(SampleBoolConverter).Assembly },
            resourceMap: resourceMap);

        Assert.True(resolver.HasConverter("BoolConverter"));
    }

    [Fact]
    public void HasConverter_MissingConverter_ReturnsFalse()
    {
        var resourceMap = XamlResourceMap.FromXaml(
            File.ReadAllText("TestFixtures/ConverterView.xaml"));
        var resolver = new ReflectionTypeResolver(
            typeof(SimpleViewModel),
            converterAssemblies: new[] { typeof(SampleBoolConverter).Assembly },
            resourceMap: resourceMap);

        Assert.False(resolver.HasConverter("MissingConverter"));
    }

    [Fact]
    public void HasConverter_WithoutConverterVerifier_ReturnsFalse()
    {
        // No converter assemblies or resource map provided
        var resolver = new ReflectionTypeResolver(typeof(SimpleViewModel));
        Assert.False(resolver.HasConverter("AnyConverter"));
    }
}
