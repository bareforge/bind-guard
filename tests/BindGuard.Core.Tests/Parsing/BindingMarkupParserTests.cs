using BindGuard.Parsing;

namespace BindGuard.Tests.Parsing;

public class BindingMarkupParserTests
{
    [Theory]
    [InlineData("{Binding Name}", "Name", null, null)]
    [InlineData("{Binding IsActive, Mode=TwoWay}", "IsActive", null, "TwoWay")]
    [InlineData("{Binding IsLoading, Converter={StaticResource BoolConverter}}", "IsLoading", "BoolConverter", null)]
    public void Parse_VariousFormats(string markup, string expectedPath, string? expectedConverter, string? expectedMode)
    {
        var result = BindingMarkupParser.Parse(markup);
        Assert.Equal(expectedPath, result.Path);
        Assert.Equal(expectedConverter, result.ConverterKey);
        Assert.Equal(expectedMode, result.Mode);
    }

    [Fact]
    public void Parse_RelativeSource_ExtractsRelativeSource()
    {
        var result = BindingMarkupParser.Parse(
            "{Binding DataContext.Foo, RelativeSource={RelativeSource AncestorType=UserControl}}");
        Assert.Equal("DataContext.Foo", result.Path);
        Assert.NotNull(result.RelativeSource);
    }
}
