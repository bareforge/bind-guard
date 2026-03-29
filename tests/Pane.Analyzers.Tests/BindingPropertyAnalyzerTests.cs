using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Pane.Analyzers;

namespace Pane.Analyzers.Tests;

public class BindingPropertyAnalyzerTests
{
    private static async Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync(
        string csharpSource,
        string xamlContent,
        string xamlFileName = "Views/MainView.xaml")
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(csharpSource);

        // Gather references: mscorlib + System.Runtime + System.ObjectModel for ICommand
        var references = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        };

        // Add all runtime assemblies to ensure types like ICommand are available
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

        var diagnostics = await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync();
        return diagnostics;
    }

    [Fact]
    public async Task PANE001_ReportedForInvalidProperty()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Name { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Text=""{Binding NonExistent}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        Assert.Contains(diagnostics, d => d.Id == "PANE001");
    }

    [Fact]
    public async Task PANE001_NotReportedForValidProperty()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Name { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Text=""{Binding Name}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001");
    }

    [Fact]
    public async Task PANE002_ReportedForMissingCommand()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Name { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <Button Command=""{Binding SaveCommand}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        Assert.Contains(diagnostics, d => d.Id == "PANE002");
    }

    [Fact]
    public async Task PANE003_ReportedForNonVmContext()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Name { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <DataTemplate>
    <TextBlock Text=""{Binding ItemName}"" />
  </DataTemplate>
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        Assert.Contains(diagnostics, d => d.Id == "PANE003");
    }

    [Fact]
    public async Task PANE004_ReportedWhenVmNotResolved()
    {
        // No VM class provided
        var cs = @"
namespace MyApp.Other
{
    public class SomeClass { }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Text=""{Binding Name}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        Assert.Contains(diagnostics, d => d.Id == "PANE004");
    }

    [Fact]
    public async Task ConventionResolver_HasProperty_Integration()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Title { get; set; }
        public int Count { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <StackPanel>
    <TextBlock Text=""{Binding Title}"" />
    <TextBlock Text=""{Binding Count}"" />
  </StackPanel>
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001");
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE002");
    }

    [Fact]
    public async Task PANE001_NotReportedForRelativeSourceBinding()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Name { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Text=""{Binding ActualWidth, RelativeSource={RelativeSource AncestorType=Window}}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        // RelativeSource binding should NOT be verified against the VM
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001");
    }

    [Fact]
    public async Task PANE001_NotReportedForElementNameBinding()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Name { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <TextBlock Text=""{Binding Path=Text, ElementName=myTextBox}"" />
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);
        // ElementName binding should NOT be verified against the VM
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001");
    }

    [Fact]
    public async Task FullPipeline_InvalidBinding_ReportsPANE001()
    {
        // Integration test: full analyzer pipeline with VM class + XAML containing invalid binding
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Title { get; set; }
        public int Count { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <StackPanel>
    <TextBlock Text=""{Binding Title}"" />
    <TextBlock Text=""{Binding Count}"" />
    <TextBlock Text=""{Binding DoesNotExist}"" />
  </StackPanel>
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);

        // Valid properties should pass
        var pane001 = diagnostics.Where(d => d.Id == "PANE001").ToList();
        Assert.Single(pane001);
        Assert.Contains("DoesNotExist", pane001[0].GetMessage());
        Assert.Contains("MainViewModel", pane001[0].GetMessage());

        // Valid bindings should not trigger warnings
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("Title"));
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("Count"));
    }

    [Fact]
    public async Task FindMember_RejectsFieldOnlyMembers()
    {
        // Fields should not be accepted as valid binding targets
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string ValidProperty { get; set; }
        public string _backingField;
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <StackPanel>
    <TextBlock Text=""{Binding ValidProperty}"" />
    <TextBlock Text=""{Binding _backingField}"" />
  </StackPanel>
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);

        // Property should pass
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("ValidProperty"));

        // Field should be reported as not found
        Assert.Contains(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("_backingField"));
    }

    [Fact]
    public async Task DataTemplateDataType_VerifiedByFullPipeline()
    {
        var cs = @"
namespace MyApp.ViewModels
{
    public class MainViewModel
    {
        public string Title { get; set; }
    }
}
namespace MyApp.Models
{
    public class ItemModel
    {
        public string ItemName { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:models=""clr-namespace:MyApp.Models"">
  <StackPanel>
    <TextBlock Text=""{Binding Title}"" />
    <DataTemplate DataType=""{x:Type models:ItemModel}"">
      <TextBlock Text=""{Binding ItemName}"" />
    </DataTemplate>
    <DataTemplate DataType=""{x:Type models:ItemModel}"">
      <TextBlock Text=""{Binding NonExistentProp}"" />
    </DataTemplate>
  </StackPanel>
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);

        // Valid root VM binding — no error
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("Title"));

        // Valid DataTemplate DataType binding — no error
        Assert.DoesNotContain(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("ItemName"));

        // Invalid DataTemplate DataType binding — PANE001 reported
        Assert.Contains(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("NonExistentProp"));
        Assert.Contains(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("ItemModel"));
    }

    [Fact]
    public async Task DataTemplateDataType_VerifiedEvenWithoutRootVm()
    {
        // No matching ViewModel for the view — but DataTemplate DataType bindings should still be verified
        var cs = @"
namespace MyApp.Models
{
    public class ItemModel
    {
        public string ItemName { get; set; }
    }
}";

        var xaml = @"<Window x:Class=""MyApp.Views.MainView""
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  xmlns:models=""clr-namespace:MyApp.Models"">
  <DataTemplate DataType=""{x:Type models:ItemModel}"">
    <TextBlock Text=""{Binding NonExistentProp}"" />
  </DataTemplate>
</Window>";

        var diagnostics = await RunAnalyzerAsync(cs, xaml);

        // PANE004 should still be reported for unresolved root VM
        Assert.Contains(diagnostics, d => d.Id == "PANE004");

        // But DataTemplate DataType binding should still be verified — PANE001 for invalid prop
        Assert.Contains(diagnostics, d => d.Id == "PANE001" && d.GetMessage().Contains("NonExistentProp"));
    }

    /// <summary>In-memory AdditionalText implementation for testing.</summary>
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
