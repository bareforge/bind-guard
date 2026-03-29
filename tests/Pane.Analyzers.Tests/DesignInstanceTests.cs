using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Pane.Analyzers;

namespace Pane.Analyzers.Tests;

public class DesignInstanceTests
{
    private static async Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync(
        string csharpSource,
        string xamlContent,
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
        var additionalText = new InMemoryAdditionalText(xamlFileName, xamlContent);

        var compilationWithAnalyzers = compilation.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(analyzer),
            new AnalyzerOptions(ImmutableArray.Create<AdditionalText>(additionalText)));

        return await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync();
    }

    [Fact]
    public void ParseDesignInstanceType_WithPrefix_ReturnsPrefixAndTypeName()
    {
        var result = XamlParser.ParseDesignInstanceType("{d:DesignInstance Type=vm:MainViewModel}");
        Assert.NotNull(result);
        Assert.Equal("vm", result!.Value.prefix);
        Assert.Equal("MainViewModel", result.Value.typeName);
    }

    [Fact]
    public void ParseDesignInstanceType_WithExtraProperties_ReturnsPrefixAndTypeName()
    {
        var result = XamlParser.ParseDesignInstanceType("{d:DesignInstance Type=vm:MainViewModel, IsDesignTimeCreatable=True}");
        Assert.NotNull(result);
        Assert.Equal("vm", result!.Value.prefix);
        Assert.Equal("MainViewModel", result.Value.typeName);
    }

    [Fact]
    public void ParseDesignInstanceType_WithoutPrefix_ReturnsNullPrefixAndTypeName()
    {
        var result = XamlParser.ParseDesignInstanceType("{d:DesignInstance Type=MainViewModel}");
        Assert.NotNull(result);
        Assert.Null(result!.Value.prefix);
        Assert.Equal("MainViewModel", result.Value.typeName);
    }

    [Fact]
    public void ParseDesignInstanceType_InvalidValue_ReturnsNull()
    {
        var result = XamlParser.ParseDesignInstanceType("not a design instance");
        Assert.Null(result);
    }

    [Fact]
    public void ExtractDesignDataContext_ReturnsValue()
    {
        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:d=""http://schemas.microsoft.com/expression/blend/2008""
  xmlns:vm=""clr-namespace:MyApp.ViewModels""
  d:DataContext=""{d:DesignInstance Type=vm:MainViewModel}"" />";

        var result = XamlParser.ExtractDesignDataContext(xaml);
        Assert.Equal("{d:DesignInstance Type=vm:MainViewModel}", result);
    }

    [Fact]
    public void ExtractDesignDataContext_ReturnsNullWhenMissing()
    {
        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" />";

        var result = XamlParser.ExtractDesignDataContext(xaml);
        Assert.Null(result);
    }

    [Fact]
    public async Task DesignInstance_UsedAsFallbackWhenConventionFails()
    {
        // Convention looks for "MyApp.ViewModels.MainViewModel" which doesn't exist.
        // Falls back to d:DesignInstance which resolves AlternativeViewModel.
        var cs = @"
namespace MyApp.ViewModels
{
    public class AlternativeViewModel
    {
        public string AlternativeProp { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:d=""http://schemas.microsoft.com/expression/blend/2008""
  xmlns:vm=""clr-namespace:MyApp.ViewModels""
  d:DataContext=""{d:DesignInstance Type=vm:AlternativeViewModel}"">
  <TextBlock Text=""{Binding AlternativeProp}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        // AlternativeProp exists on AlternativeViewModel, so no PANE001
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001");
        // No PANE004 because DesignInstance resolved successfully
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE004");
    }

    [Fact]
    public async Task DesignInstance_TakesPriorityOverConvention()
    {
        // Both convention (MainViewModel) and DesignInstance (AlternativeViewModel) resolve.
        // DesignInstance should win — "ConventionOnlyProp" exists on MainViewModel but not AlternativeViewModel.
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string ConventionOnlyProp { get; set; }
    }
    public class AlternativeViewModel
    {
        public string AlternativeProp { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:d=""http://schemas.microsoft.com/expression/blend/2008""
  xmlns:vm=""clr-namespace:MyApp.ViewModels""
  d:DataContext=""{d:DesignInstance Type=vm:AlternativeViewModel}"">
  <TextBlock Text=""{Binding ConventionOnlyProp}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        // DesignInstance resolves AlternativeViewModel which does NOT have ConventionOnlyProp — PANE001
        Assert.Contains(diagnostics, d => d.Id == "PANE001");
    }

    [Fact]
    public async Task DesignInstance_VerifiesAgainstDesignInstanceType()
    {
        // AlternativeProp exists only on AlternativeViewModel (DesignInstance), not on MainViewModel (Convention).
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string ConventionOnlyProp { get; set; }
    }
    public class AlternativeViewModel
    {
        public string AlternativeProp { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:d=""http://schemas.microsoft.com/expression/blend/2008""
  xmlns:vm=""clr-namespace:MyApp.ViewModels""
  d:DataContext=""{d:DesignInstance Type=vm:AlternativeViewModel}"">
  <TextBlock Text=""{Binding AlternativeProp}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        // AlternativeProp exists on AlternativeViewModel (DesignInstance wins) — no PANE001
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001");
    }

    [Fact]
    public async Task DesignInstance_FallsBackToConvention_WhenDesignInstanceNotResolvable()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Name { get; set; }
    }
}";

        // d:DesignInstance references a type that doesn't exist, should fall back to convention
        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:d=""http://schemas.microsoft.com/expression/blend/2008""
  xmlns:vm=""clr-namespace:MyApp.ViewModels""
  d:DataContext=""{d:DesignInstance Type=vm:NonExistentViewModel}"">
  <TextBlock Text=""{Binding Name}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        // Falls back to convention (MainViewModel), Name exists, so no error
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001");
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
