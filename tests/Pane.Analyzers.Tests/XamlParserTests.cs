using Pane.Analyzers;

namespace Pane.Analyzers.Tests;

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
}
