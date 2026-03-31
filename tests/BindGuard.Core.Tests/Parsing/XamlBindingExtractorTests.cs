using BindGuard.Parsing;

namespace BindGuard.Tests.Parsing;

public class XamlBindingExtractorTests
{
    [Fact]
    public void Extract_SimpleView_FindsAllBindings()
    {
        var extractor = new XamlBindingExtractor();
        var bindings = extractor.ExtractFromString(File.ReadAllText("TestFixtures/SimpleView.xaml"));
        Assert.Equal(5, bindings.Count);
        Assert.Contains(bindings, b => b.Path == "Name" && b.TargetProperty == "Text");
        Assert.Contains(bindings, b => b.Path == "IsActive" && b.Mode == "TwoWay");
        Assert.Contains(bindings, b => b.Path == "SaveCommand" && b.TargetProperty == "Command");
    }
}
