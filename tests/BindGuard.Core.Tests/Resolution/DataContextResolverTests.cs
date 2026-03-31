using BindGuard.Resolution;
using BindGuard.Tests.TestFixtures;

namespace BindGuard.Tests.Resolution;

public class DataContextResolverTests
{
    [Fact]
    public void Resolve_DesignInstance_ReturnsCorrectType()
    {
        var xamlInfo = XamlFileInfo.FromFile("TestFixtures/DesignInstanceView.xaml");
        var resolver = new DataContextResolver(new[] { typeof(SimpleViewModel).Assembly });
        var type = resolver.Resolve(xamlInfo);
        Assert.Equal(typeof(SimpleViewModel), type);
    }

    [Fact]
    public void Resolve_Convention_ViewToViewModel()
    {
        var xamlInfo = new XamlFileInfo
        {
            FilePath = "Views/ConventionTestView.xaml",
            XClass = "BindGuard.Tests.TestFixtures.Views.ConventionTestView",
            NamespaceMappings = new Dictionary<string, string>(),
        };
        var resolver = new DataContextResolver(new[] { typeof(SimpleViewModel).Assembly });
        var type = resolver.Resolve(xamlInfo);
        Assert.Equal(typeof(TestFixtures.ViewModels.ConventionTestViewModel), type);
    }

    [Fact]
    public void Resolve_ExplicitMapping_TakesPriority()
    {
        var xamlInfo = new XamlFileInfo
        {
            FilePath = "SomeView.xaml",
            XClass = null,
            NamespaceMappings = new Dictionary<string, string>(),
        };
        var mappings = new Dictionary<string, Type>
        {
            ["SomeView.xaml"] = typeof(SimpleViewModel),
        };
        var resolver = new DataContextResolver(new[] { typeof(SimpleViewModel).Assembly })
            .WithExplicitMappings(mappings);
        var type = resolver.Resolve(xamlInfo);
        Assert.Equal(typeof(SimpleViewModel), type);
    }

    [Fact]
    public void Resolve_NoMatch_ReturnsNull()
    {
        var xamlInfo = new XamlFileInfo
        {
            FilePath = "Unknown.xaml",
            XClass = "Some.Unknown.View",
            NamespaceMappings = new Dictionary<string, string>(),
        };
        var resolver = new DataContextResolver(new[] { typeof(SimpleViewModel).Assembly });
        var type = resolver.Resolve(xamlInfo);
        Assert.Null(type);
    }
}
