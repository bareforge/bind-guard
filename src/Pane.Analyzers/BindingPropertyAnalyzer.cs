using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Pane.Analyzers;

/// <summary>
/// Roslyn Analyzer that verifies XAML binding paths against ViewModel properties at build time.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BindingPropertyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>PANE001: Property not found on ViewModel type.</summary>
    public static readonly DiagnosticDescriptor PropertyNotFound = new DiagnosticDescriptor(
        id: "PANE001",
        title: "Binding property not found",
        messageFormat: "Property '{0}' not found on type '{1}'",
        category: "Pane.Binding",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The binding path references a property that does not exist on the resolved ViewModel type.",
        customTags: new[] { WellKnownDiagnosticTags.CompilationEnd });

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(PropertyNotFound);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationAction(AnalyzeCompilation);
    }

    private static void AnalyzeCompilation(CompilationAnalysisContext context)
    {
        var additionalFiles = context.Options.AdditionalFiles;

        foreach (var file in additionalFiles)
        {
            if (!file.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
                continue;

            var sourceText = file.GetText(context.CancellationToken);
            if (sourceText == null)
                continue;

            var xamlContent = sourceText.ToString();

            string? xClass;
            List<BindingEntry> bindings;
            try
            {
                xClass = XamlParser.ExtractXClass(xamlContent);
                bindings = XamlParser.ExtractBindings(xamlContent);
            }
            catch
            {
                // If XAML parsing fails, skip this file silently for the PoC
                continue;
            }

            if (string.IsNullOrEmpty(xClass))
                continue;

            var vmName = ConventionResolver.ResolveViewModelName(xClass!);
            var vmType = context.Compilation.GetTypeByMetadataName(vmName);
            if (vmType == null)
                continue; // VM type not found in compilation; skip

            foreach (var binding in bindings)
            {
                if (!binding.IsRootVmTarget)
                    continue; // Skip non-root-VM bindings (DataTemplate, Setter, etc.)

                if (string.IsNullOrEmpty(binding.Path))
                    continue;

                if (!HasProperty(vmType, binding.Path))
                {
                    var diagnostic = Diagnostic.Create(
                        PropertyNotFound,
                        Location.None, // PoC: position info comes in v0.0.12
                        binding.Path,
                        vmType.ToDisplayString());

                    context.ReportDiagnostic(diagnostic);
                }
            }
        }
    }

    /// <summary>
    /// Checks if the given type has the property specified by the binding path.
    /// Walks dotted segments (e.g. "Address.City").
    /// Also handles RelayCommand pattern (FooCommand maps to Foo + "Command" property or field).
    /// </summary>
    private static bool HasProperty(INamedTypeSymbol type, string path)
    {
        var segments = path.Split('.');
        ITypeSymbol currentType = type;

        foreach (var segment in segments)
        {
            if (currentType == null)
                return false;

            var member = FindMember(currentType, segment);
            if (member == null)
                return false;

            currentType = GetMemberType(member)!;
        }

        return true;
    }

    private static ISymbol? FindMember(ITypeSymbol type, string name)
    {
        var current = type;
        while (current != null)
        {
            var member = current.GetMembers(name)
                .FirstOrDefault(m => m.Kind == SymbolKind.Property || m.Kind == SymbolKind.Field);

            if (member != null)
                return member;

            current = current.BaseType;
        }

        return null;
    }

    private static ITypeSymbol? GetMemberType(ISymbol member)
    {
        return member switch
        {
            IPropertySymbol prop => prop.Type as INamedTypeSymbol,
            IFieldSymbol field => field.Type as INamedTypeSymbol,
            _ => null,
        };
    }
}
