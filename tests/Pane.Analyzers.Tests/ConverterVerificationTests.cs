using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Pane.Analyzers;

namespace Pane.Analyzers.Tests;

public class ConverterVerificationTests
{
    private static async Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync(
        string csharpSource,
        string xamlContent,
        string? appXamlContent = null,
        string xamlFileName = "Views/MainView.xaml")
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(csharpSource);

        var references = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        };

        var runtimeDir = System.IO.Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var runtimeAssembly = System.IO.Path.Combine(runtimeDir, "System.Runtime.dll");
        if (System.IO.File.Exists(runtimeAssembly))
            references.Add(MetadataReference.CreateFromFile(runtimeAssembly));

        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            new[] { syntaxTree },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var analyzer = new BindingPropertyAnalyzer();
        var additionalTexts = new List<AdditionalText>
        {
            new InMemoryAdditionalText(xamlFileName, xamlContent),
        };

        if (appXamlContent != null)
            additionalTexts.Add(new InMemoryAdditionalText("App.xaml", appXamlContent));

        var compilationWithAnalyzers = compilation.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(analyzer),
            new AnalyzerOptions(ImmutableArray.CreateRange(additionalTexts)));

        return await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync();
    }

    [Fact]
    public void ExtractConverterKey_ReturnsKeyFromStaticResource()
    {
        var key = XamlParser.ExtractConverterKey("{Binding Name, Converter={StaticResource BoolToVis}}");
        Assert.Equal("BoolToVis", key);
    }

    [Fact]
    public void ExtractConverterKey_ReturnsNullWhenNoConverter()
    {
        var key = XamlParser.ExtractConverterKey("{Binding Name}");
        Assert.Null(key);
    }

    [Fact]
    public void ExtractResourceKeys_FindsKeys()
    {
        var xaml = @"<Application xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:local=""clr-namespace:MyApp.Converters"">
  <Application.Resources>
    <local:BoolToVisConverter x:Key=""BoolToVis"" />
    <local:InvertBoolConverter x:Key=""InvertBool"" />
  </Application.Resources>
</Application>";

        var keys = XamlParser.ExtractResourceKeys(xaml);
        Assert.Contains("BoolToVis", keys);
        Assert.Contains("InvertBool", keys);
        Assert.Equal(2, keys.Count);
    }

    [Fact]
    public async Task PANE005_ReportedForMissingConverterResource()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public bool IsActive { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Visibility=""{Binding IsActive, Converter={StaticResource MissingConverter}}"" />
</Window>";

        var appXaml = @"<Application xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:local=""clr-namespace:MyApp.Converters"">
  <Application.Resources>
    <local:BoolToVisConverter x:Key=""BoolToVis"" />
  </Application.Resources>
</Application>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml, appXaml);
        Assert.Contains(diagnostics, d => d.Id == "PANE005");
    }

    [Fact]
    public async Task PANE005_NotReportedForExistingConverterResource()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public bool IsActive { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Visibility=""{Binding IsActive, Converter={StaticResource BoolToVis}}"" />
</Window>";

        var appXaml = @"<Application xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:local=""clr-namespace:MyApp.Converters"">
  <Application.Resources>
    <local:BoolToVisConverter x:Key=""BoolToVis"" />
  </Application.Resources>
</Application>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml, appXaml);
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE005");
    }

    [Fact]
    public async Task PANE005_NotReportedWhenNoAppXaml()
    {
        // When no App.xaml is provided, we have no resource info, so skip the check
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public bool IsActive { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Visibility=""{Binding IsActive, Converter={StaticResource AnyConverter}}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml, appXamlContent: null);
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE005");
    }

    [Fact]
    public async Task PANE005_ReportedWhenAppXamlExistsButHasNoKeys()
    {
        // App.xaml exists but defines zero resource keys — PANE005 should still fire
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public bool IsActive { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Visibility=""{Binding IsActive, Converter={StaticResource MissingConverter}}"" />
</Window>";

        var appXaml = @"<Application xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <Application.Resources />
</Application>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml, appXaml);
        Assert.Contains(diagnostics, d => d.Id == "PANE005");
    }

    [Fact]
    public async Task PANE005_NotReportedForLocalResource()
    {
        // Converter is defined in the View's own resources, not in App.xaml
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public bool IsActive { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:local=""clr-namespace:MyApp.Converters"">
  <Window.Resources>
    <local:BoolToVisConverter x:Key=""LocalConverter"" />
  </Window.Resources>
  <TextBlock Visibility=""{Binding IsActive, Converter={StaticResource LocalConverter}}"" />
</Window>";

        var appXaml = @"<Application xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <Application.Resources />
</Application>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml, appXaml);
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE005");
    }

    [Fact]
    public void ExtractConverterKey_HandlesResourceKeySyntax()
    {
        var key = XamlParser.ExtractConverterKey("{Binding Name, Converter={StaticResource ResourceKey=BoolToVis}}");
        Assert.Equal("BoolToVis", key);
    }

    private sealed class InMemoryAdditionalText : AdditionalText
    {
        private readonly SourceText _text;
        public override string Path { get; }

        public InMemoryAdditionalText(string path, string content)
        {
            Path = path;
            _text = SourceText.From(content);
        }

        public override SourceText? GetText(System.Threading.CancellationToken cancellationToken = default)
            => _text;
    }
}
