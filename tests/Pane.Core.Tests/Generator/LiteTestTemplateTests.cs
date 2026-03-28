using Pane.Generator.Templates;

namespace Pane.Tests.Generator;

public class LiteTestTemplateTests
{
    [Fact]
    public void Generate_WithBindings_ProducesValidCode()
    {
        var model = new LiteTestModel
        {
            XamlRelativePath = "Views/SimpleView.xaml",
            XamlAbsolutePath = @"C:\test\Views\SimpleView.xaml",
            ViewModelFullName = "Pane.Tests.TestFixtures.SimpleViewModel",
            TestNamespace = "Pane.Tests.Generated",
            TestClassName = "SimpleViewBindingTests",
            Version = "0.0.4",
            PropertyBindings = new[] { "Name", "IsActive", "Count" },
            CommandBindings = new[] { "SaveCommand", "LoadCommand" },
            ConverterKeys = Array.Empty<string>(),
        };

        var code = LiteTestTemplate.Generate(model);
        Assert.Contains("class SimpleViewBindingTests", code);
        Assert.Contains("AllBindings_ExistOnViewModel", code);
        Assert.Contains("AllCommands_ExistOnViewModel", code);
        Assert.Contains("HasCommand(\"SaveCommand\")", code);
    }

    [Fact]
    public void Generate_NoCommands_OmitsCommandTest()
    {
        var model = new LiteTestModel
        {
            XamlRelativePath = "Views/NoCommandView.xaml",
            XamlAbsolutePath = @"C:\test\Views\NoCommandView.xaml",
            ViewModelFullName = "Some.ViewModel",
            TestNamespace = "Some.Tests",
            TestClassName = "NoCommandViewTests",
            Version = "0.0.4",
            PropertyBindings = new[] { "Name" },
            CommandBindings = Array.Empty<string>(),
            ConverterKeys = Array.Empty<string>(),
        };

        var code = LiteTestTemplate.Generate(model);
        Assert.Contains("AllBindings_ExistOnViewModel", code);
        Assert.DoesNotContain("AllCommands_ExistOnViewModel", code);
    }
}
