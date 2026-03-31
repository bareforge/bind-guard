using BindGuard.Analyzers;

namespace BindGuard.Analyzers.Tests;

public class XamlParserTests
{
    [Fact]
    public void ExtractXClass_ReturnsClassName()
    {
        var xaml = @"<Window x:Class=""MyApp.Views.MainView"" xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" />";
        Assert.Equal("MyApp.Views.MainView", XamlParser.ExtractXClass(xaml));
    }

    [Fact]
    public void ExtractBindings_FindsBindingPaths()
    {
        var xaml = @"<Window x:Class=""MyApp.Views.MainView"" xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""><TextBlock Text=""{Binding Name}"" /></Window>";
        var bindings = XamlParser.ExtractBindings(xaml);
        Assert.Single(bindings);
        Assert.Equal("Name", bindings[0].Path);
        Assert.True(bindings[0].IsRootVmTarget);
    }

    [Fact]
    public void ExtractBindings_SkipsDataTemplate()
    {
        var xaml = @"<Window x:Class=""MyApp.Views.MainView"" xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""><DataTemplate><TextBlock Text=""{Binding ItemName}"" /></DataTemplate></Window>";
        var bindings = XamlParser.ExtractBindings(xaml);
        Assert.Single(bindings);
        Assert.False(bindings[0].IsRootVmTarget);
    }

    [Fact]
    public void ExtractBindings_PopulatesColumnNumber()
    {
        // Multi-line XAML so we can verify line and column
        var xaml = "<Window x:Class=\"MyApp.Views.MainView\"\n"
                 + "  xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\n"
                 + "  xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">\n"
                 + "  <TextBlock Text=\"{Binding Name}\" />\n"
                 + "</Window>";

        var bindings = XamlParser.ExtractBindings(xaml);
        Assert.Single(bindings);
        Assert.Equal("Name", bindings[0].Path);
        Assert.Equal(4, bindings[0].LineNumber);
        Assert.True(bindings[0].ColumnNumber > 0, "ColumnNumber should be populated");
        Assert.True(bindings[0].Length > 0, "Length should be populated");
    }

    [Fact]
    public void ExtractBindings_DataTemplateWithDataType_CapturesDataType()
    {
        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:local=""clr-namespace:MyApp.Models"">
  <DataTemplate DataType=""{x:Type local:RecipeFileItem}"">
    <TextBlock Text=""{Binding FileName}"" />
  </DataTemplate>
</Window>";

        var bindings = XamlParser.ExtractBindings(xaml);
        Assert.Single(bindings);
        Assert.Equal("FileName", bindings[0].Path);
        Assert.Equal("resolved:MyApp.Models.RecipeFileItem", bindings[0].DataTemplateDataType);
        Assert.True(bindings[0].IsRootVmTarget, "Should be root VM target when DataType is present");
    }

    [Fact]
    public void ExtractNamespaceMappings_ReturnsClrNamespaces()
    {
        var xaml = @"<Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:local=""clr-namespace:MyApp.Models;assembly=MyApp""
  xmlns:vm=""clr-namespace:MyApp.ViewModels"" />";

        var mappings = XamlParser.ExtractNamespaceMappings(xaml);
        Assert.Equal(2, mappings.Count);
        Assert.Equal("MyApp.Models", mappings["local"]);
        Assert.Equal("MyApp.ViewModels", mappings["vm"]);
    }

    [Fact]
    public void ExtractBindings_StyleDataTriggerBinding_IsNonVmContext()
    {
        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <Window.Style>
    <Style TargetType=""Window"">
      <Style.Triggers>
        <DataTrigger Binding=""{Binding IsActive}"" Value=""True"">
          <Setter Property=""Title"" Value=""Active"" />
        </DataTrigger>
      </Style.Triggers>
    </Style>
  </Window.Style>
</Window>";

        var bindings = XamlParser.ExtractBindings(xaml);
        Assert.Single(bindings);
        Assert.Equal("IsActive", bindings[0].Path);
        Assert.False(bindings[0].IsRootVmTarget, "DataTrigger inside Style should be non-VM context");
    }

    [Fact]
    public void ExtractBindings_MultiDataTriggerBinding_IsNonVmContext()
    {
        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <Window.Style>
    <Style TargetType=""Window"">
      <Style.Triggers>
        <MultiDataTrigger>
          <MultiDataTrigger.Conditions>
            <Condition Binding=""{Binding IsReady}"" Value=""True"" />
          </MultiDataTrigger.Conditions>
        </MultiDataTrigger>
      </Style.Triggers>
    </Style>
  </Window.Style>
</Window>";

        var bindings = XamlParser.ExtractBindings(xaml);
        Assert.Single(bindings);
        Assert.Equal("IsReady", bindings[0].Path);
        Assert.False(bindings[0].IsRootVmTarget, "MultiDataTrigger inside Style should be non-VM context");
    }
}
