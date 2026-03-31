using BindGuard.Parsing;

namespace BindGuard.Tests.Parsing;

public class AdvancedExtractorTests
{
    [Fact]
    public void Extract_TemplateBinding_SetsIsTemplateBinding()
    {
        var xaml = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <ContentControl Content="{TemplateBinding Content}" />
            </UserControl>
            """;

        var extractor = new XamlBindingExtractor();
        var bindings = extractor.ExtractFromString(xaml);

        var templateBinding = Assert.Single(bindings);
        Assert.True(templateBinding.IsTemplateBinding);
        Assert.Equal("Content", templateBinding.Path);
        Assert.False(templateBinding.IsDataContextBinding);
    }

    [Fact]
    public void Extract_MultiBinding_ExtractsChildBindings()
    {
        var xaml = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <TextBlock>
                    <TextBlock.Text>
                        <MultiBinding StringFormat="{}{0} - {1}">
                            <Binding Path="FirstName" />
                            <Binding Path="LastName" />
                        </MultiBinding>
                    </TextBlock.Text>
                </TextBlock>
            </UserControl>
            """;

        var extractor = new XamlBindingExtractor();
        var bindings = extractor.ExtractFromString(xaml);

        Assert.Equal(2, bindings.Count);
        Assert.Contains(bindings, b => b.Path == "FirstName");
        Assert.Contains(bindings, b => b.Path == "LastName");
    }

    [Fact]
    public void Extract_AdvancedView_FindsAllBindingTypes()
    {
        var extractor = new XamlBindingExtractor();
        var bindings = extractor.ExtractFromString(File.ReadAllText("TestFixtures/AdvancedView.xaml"));

        // Normal bindings
        Assert.Contains(bindings, b => b.Path == "Title" && b.IsDataContextBinding);

        // Nested path
        Assert.Contains(bindings, b => b.Path == "Navigation.CurrentPage" && b.IsDataContextBinding);

        // RelativeSource AncestorType
        Assert.Contains(bindings, b => b.Path == "DataContext.ParentTitle" && b.IsAncestorDataContextBinding);

        // RelativeSource Self (skipped, not DataContext)
        Assert.Contains(bindings, b => b.Path == "ActualWidth" && !b.IsDataContextBinding);

        // ElementName (skipped, not DataContext)
        Assert.Contains(bindings, b => b.ElementName == "SearchBox" && !b.IsDataContextBinding);

        // TemplateBinding
        Assert.Contains(bindings, b => b.IsTemplateBinding && b.Path == "Content");

        // Command
        Assert.Contains(bindings, b => b.Path == "DeleteCommand" && b.TargetProperty == "Command");
    }
}
