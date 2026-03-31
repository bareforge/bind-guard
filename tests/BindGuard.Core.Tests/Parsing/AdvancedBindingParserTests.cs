using BindGuard.Parsing;

namespace BindGuard.Tests.Parsing;

public class AdvancedBindingParserTests
{
    [Fact]
    public void Parse_RelativeSourceAncestorType_ParsesDetail()
    {
        var result = BindingMarkupParser.Parse(
            "{Binding DataContext.Foo, RelativeSource={RelativeSource AncestorType=UserControl}}");

        Assert.Equal("DataContext.Foo", result.Path);
        Assert.NotNull(result.RelativeSourceDetail);
        Assert.Equal("UserControl", result.RelativeSourceDetail!.AncestorType);
        Assert.Equal("FindAncestor", result.RelativeSourceDetail.Mode);
        Assert.Equal(1, result.RelativeSourceDetail.AncestorLevel);
    }

    [Fact]
    public void Parse_RelativeSourceSelf_ParsesMode()
    {
        var result = BindingMarkupParser.Parse(
            "{Binding ActualWidth, RelativeSource={RelativeSource Self}}");

        Assert.Equal("ActualWidth", result.Path);
        Assert.NotNull(result.RelativeSourceDetail);
        Assert.Null(result.RelativeSourceDetail!.AncestorType);
        Assert.Equal("Self", result.RelativeSourceDetail.Mode);
    }

    [Fact]
    public void ParseTemplateBinding_ExtractsPath()
    {
        var result = BindingMarkupParser.ParseTemplateBinding("{TemplateBinding Content}");

        Assert.Equal("Content", result.Path);
        Assert.True(result.IsTemplateBinding);
    }

    [Fact]
    public void Parse_AncestorTypeBinding_IsAncestorDataContextBinding()
    {
        var result = BindingMarkupParser.Parse(
            "{Binding DataContext.ParentTitle, RelativeSource={RelativeSource AncestorType=UserControl}}");

        Assert.True(result.IsAncestorDataContextBinding);
        Assert.False(result.IsDataContextBinding);
    }

    [Fact]
    public void Parse_NormalBinding_NotAncestorDataContextBinding()
    {
        var result = BindingMarkupParser.Parse("{Binding Title}");

        Assert.False(result.IsAncestorDataContextBinding);
        Assert.True(result.IsDataContextBinding);
    }

    [Fact]
    public void Parse_TemplateBinding_NotDataContextBinding()
    {
        var result = BindingMarkupParser.ParseTemplateBinding("{TemplateBinding Content}");

        Assert.False(result.IsDataContextBinding);
        Assert.True(result.IsTemplateBinding);
    }
}
