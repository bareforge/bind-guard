using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BindGuard.Analyzers;

/// <summary>
/// Roslyn Analyzer that verifies XAML binding paths against ViewModel properties at build time.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BindingPropertyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>BG001: Property not found on ViewModel type.</summary>
    public static readonly DiagnosticDescriptor PropertyNotFound = new DiagnosticDescriptor(
        id: "BG001",
        title: "Binding property not found",
        messageFormat: "Property '{0}' not found on type '{1}'",
        category: "BindGuard.Binding",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The binding path references a property that does not exist on the resolved ViewModel type.",
        customTags: new[] { WellKnownDiagnosticTags.CompilationEnd });

    /// <summary>BG002: Command not found on ViewModel type.</summary>
    public static readonly DiagnosticDescriptor CommandNotFound = new DiagnosticDescriptor(
        id: "BG002",
        title: "Command not found on ViewModel",
        messageFormat: "Command '{0}' not found on type '{1}' (no matching property or [RelayCommand] method)",
        category: "BindGuard.Binding",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The binding path references a command that does not exist on the resolved ViewModel type.",
        customTags: new[] { WellKnownDiagnosticTags.CompilationEnd });

    /// <summary>BG003: Binding in non-VM context (skipped).</summary>
    public static readonly DiagnosticDescriptor SkippedBinding = new DiagnosticDescriptor(
        id: "BG003",
        title: "Binding in non-VM context (skipped)",
        messageFormat: "Binding '{0}' in {1} context was not verified",
        category: "BindGuard.Binding",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "The binding is inside a DataTemplate or similar non-VM context and was not verified.",
        customTags: new[] { WellKnownDiagnosticTags.CompilationEnd });

    /// <summary>BG004: ViewModel type not resolved.</summary>
    public static readonly DiagnosticDescriptor UnresolvedVm = new DiagnosticDescriptor(
        id: "BG004",
        title: "ViewModel type not resolved",
        messageFormat: "Could not resolve ViewModel type for '{0}'",
        category: "BindGuard.Binding",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "The ViewModel type could not be resolved from the compilation.",
        customTags: new[] { WellKnownDiagnosticTags.CompilationEnd });

    /// <summary>BG005: Converter resource not found.</summary>
    public static readonly DiagnosticDescriptor ConverterNotFound = new DiagnosticDescriptor(
        id: "BG005",
        title: "Converter resource not found",
        messageFormat: "Converter resource '{0}' not found in XAML resources",
        category: "BindGuard.Binding",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The binding references a StaticResource converter that could not be found in App.xaml or merged resource dictionaries.",
        customTags: new[] { WellKnownDiagnosticTags.CompilationEnd });

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(PropertyNotFound, CommandNotFound, SkippedBinding, UnresolvedVm, ConverterNotFound);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationAction(AnalyzeCompilation);
    }

    private static void AnalyzeCompilation(CompilationAnalysisContext context)
    {
        var additionalFiles = context.Options.AdditionalFiles;

        // Build global resource key set from App.xaml (if present among additional files)
        var resourceInfo = BuildGlobalResourceInfo(additionalFiles, context.CancellationToken);

        foreach (var file in additionalFiles)
        {
            if (!file.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
                continue;

            var sourceText = file.GetText(context.CancellationToken);
            if (sourceText == null)
                continue;

            var xamlContent = sourceText.ToString();

            // Build per-file local resource keys
            var localKeys = new HashSet<string>(StringComparer.Ordinal);
            if (!IsAppXaml(file.Path))
            {
                try
                {
                    foreach (var key in XamlParser.ExtractResourceKeys(xamlContent))
                        localKeys.Add(key);
                }
                catch
                {
                    // Malformed XAML — skip local key extraction
                }
            }

            AnalyzeXamlFile(context, file, sourceText, xamlContent, resourceInfo, localKeys);
        }
    }

    /// <summary>
    /// Tracks whether App.xaml was found and the global resource keys extracted from it.
    /// </summary>
    private sealed class ResourceInfo
    {
        public bool AppXamlFound { get; set; }
        public HashSet<string> GlobalKeys { get; } = new HashSet<string>(StringComparer.Ordinal);
    }

    /// <summary>
    /// Builds global resource info from App.xaml (if present among additional files).
    /// Only App.xaml contributes to the global resource key set.
    /// </summary>
    private static ResourceInfo BuildGlobalResourceInfo(
        ImmutableArray<AdditionalText> additionalFiles,
        System.Threading.CancellationToken cancellationToken)
    {
        var info = new ResourceInfo();

        foreach (var file in additionalFiles)
        {
            if (!file.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!IsAppXaml(file.Path))
                continue;

            info.AppXamlFound = true;

            var sourceText = file.GetText(cancellationToken);
            if (sourceText == null)
                continue;

            var content = sourceText.ToString();

            try
            {
                var extractedKeys = XamlParser.ExtractResourceKeys(content);
                foreach (var key in extractedKeys)
                    info.GlobalKeys.Add(key);
            }
            catch
            {
                // Malformed XAML is not our concern — the XAML compiler owns that.
            }
        }

        return info;
    }

    private static bool IsAppXaml(string path)
    {
        var fileName = System.IO.Path.GetFileName(path);
        return fileName.Equals("App.xaml", StringComparison.OrdinalIgnoreCase);
    }

    private static void AnalyzeXamlFile(
        CompilationAnalysisContext context,
        AdditionalText file,
        Microsoft.CodeAnalysis.Text.SourceText sourceText,
        string xamlContent,
        ResourceInfo resourceInfo,
        HashSet<string> localResourceKeys)
    {
        string? xClass;
        List<BindingEntry> bindings;
        Dictionary<string, string> nsMappings;
        string? designDcValue;
        try
        {
            xClass = XamlParser.ExtractXClass(xamlContent);
            bindings = XamlParser.ExtractBindings(xamlContent);
            nsMappings = XamlParser.ExtractNamespaceMappings(xamlContent);
            designDcValue = XamlParser.ExtractDesignDataContext(xamlContent);
        }
        catch
        {
            // Invalid or malformed XAML in the project is not the analyzer's problem.
            // The XAML compiler will report its own errors. Swallowing here avoids
            // crashing the analyzer pipeline on files the user hasn't finished editing.
            return;
        }

        if (string.IsNullOrEmpty(xClass))
            return;

        // d:DesignInstance takes priority (explicit developer override), then naming convention
        INamedTypeSymbol? vmType = null;
        var vmName = ConventionResolver.ResolveViewModelName(xClass!);

        if (designDcValue != null)
        {
            vmType = ResolveDesignInstanceType(designDcValue, nsMappings, context.Compilation);
        }

        if (vmType == null)
        {
            vmType = context.Compilation.GetTypeByMetadataName(vmName);
        }

        if (vmType == null)
        {
            var loc = CreateLocation(file, sourceText, 1, 1, 0);
            context.ReportDiagnostic(Diagnostic.Create(UnresolvedVm, loc, vmName));
            // Don't return early — DataTemplate DataType bindings can still be verified
        }

        foreach (var binding in bindings)
        {
            if (string.IsNullOrEmpty(binding.Path))
                continue;

            var loc = CreateLocation(file, sourceText, binding.LineNumber, binding.ColumnNumber, binding.Length);

            // If binding has DataTemplateDataType, resolve against that type
            if (binding.DataTemplateDataType != null)
            {
                var dtType = ResolveDataType(binding.DataTemplateDataType, nsMappings, context.Compilation);
                if (dtType != null)
                {
                    VerifyBinding(context, binding, dtType, loc);
                    VerifyConverter(context, binding, resourceInfo, localResourceKeys, loc);
                    continue;
                }
                // Could not resolve DataType; report as skipped
                context.ReportDiagnostic(Diagnostic.Create(SkippedBinding, loc, binding.Path, "DataTemplate (unresolved DataType)"));
                continue;
            }

            if (!binding.IsRootVmTarget)
            {
                // Skipped binding (non-VM context without DataType)
                context.ReportDiagnostic(Diagnostic.Create(SkippedBinding, loc, binding.Path, "non-VM"));
                continue;
            }

            // Root VM bindings require a resolved VM type
            if (vmType == null)
                continue;

            VerifyBinding(context, binding, vmType, loc);
            VerifyConverter(context, binding, resourceInfo, localResourceKeys, loc);
        }
    }

    private static void VerifyBinding(
        CompilationAnalysisContext context,
        BindingEntry binding,
        INamedTypeSymbol targetType,
        Location loc)
    {
        if (!HasProperty(targetType, binding.Path))
        {
            bool isCommand = binding.Path.EndsWith("Command", StringComparison.Ordinal);
            var descriptor = isCommand ? CommandNotFound : PropertyNotFound;
            context.ReportDiagnostic(Diagnostic.Create(descriptor, loc, binding.Path, targetType.ToDisplayString()));
        }
    }

    /// <summary>
    /// Verifies that if the binding uses a StaticResource converter, the resource key exists.
    /// Checks local resources first, then global (App.xaml) resources.
    /// </summary>
    private static void VerifyConverter(
        CompilationAnalysisContext context,
        BindingEntry binding,
        ResourceInfo resourceInfo,
        HashSet<string> localResourceKeys,
        Location loc)
    {
        if (binding.ConverterResourceKey == null)
            return;

        if (!resourceInfo.AppXamlFound)
            return; // No App.xaml in additional files; skip check entirely

        // Check local resources first, then global
        if (localResourceKeys.Contains(binding.ConverterResourceKey))
            return;

        if (resourceInfo.GlobalKeys.Contains(binding.ConverterResourceKey))
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            ConverterNotFound, loc, binding.ConverterResourceKey));
    }

    /// <summary>
    /// Resolves a d:DesignInstance Type value to a type symbol.
    /// Supports "{d:DesignInstance Type=prefix:TypeName}" form.
    /// </summary>
    private static INamedTypeSymbol? ResolveDesignInstanceType(
        string designDcValue,
        Dictionary<string, string> nsMappings,
        Compilation compilation)
    {
        var typeInfo = XamlParser.ParseDesignInstanceType(designDcValue);
        if (typeInfo == null)
            return null;

        var prefix = typeInfo.Value.prefix;
        var typeName = typeInfo.Value.typeName;

        if (prefix != null)
        {
            if (!nsMappings.TryGetValue(prefix, out var clrNamespace))
                return null;

            var fullName = clrNamespace + "." + typeName;
            return compilation.GetTypeByMetadataName(fullName);
        }

        // No prefix — try as fully qualified name
        return compilation.GetTypeByMetadataName(typeName);
    }

    /// <summary>
    /// Creates a Location from AdditionalFile text using binding line/column info.
    /// </summary>
    private static Location CreateLocation(AdditionalText file, Microsoft.CodeAnalysis.Text.SourceText sourceText, int line, int column, int length)
    {
        if (line <= 0 || column <= 0)
            return Location.None;

        try
        {
            // Lines are 0-based in SourceText, but our line/column are 1-based
            var lineIndex = line - 1;
            if (lineIndex >= sourceText.Lines.Count)
                return Location.None;

            var textLine = sourceText.Lines[lineIndex];
            var colOffset = column - 1;
            var start = textLine.Start + Math.Min(colOffset, textLine.Span.Length);
            var end = Math.Min(start + Math.Max(length, 1), sourceText.Length);

            var span = Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(start, end);
            var lineSpan = sourceText.Lines.GetLinePositionSpan(span);
            return Location.Create(file.Path, span, lineSpan);
        }
        catch
        {
            // Line/column arithmetic can fail if the XAML was modified between
            // parsing and location creation. Fall back to Location.None rather
            // than crashing the analyzer.
            return Location.None;
        }
    }

    /// <summary>
    /// Resolves a DataTemplate DataType value to a type symbol.
    /// Supports "{x:Type prefix:TypeName}" and plain "prefix:TypeName" forms.
    /// </summary>
    private static INamedTypeSymbol? ResolveDataType(
        string dataTypeValue,
        Dictionary<string, string> nsMappings,
        Compilation compilation)
    {
        var value = dataTypeValue.Trim();

        // Handle pre-resolved form from XamlParser: "resolved:Namespace.TypeName"
        if (value.StartsWith("resolved:", StringComparison.Ordinal))
        {
            var resolvedName = value.Substring("resolved:".Length);
            return compilation.GetTypeByMetadataName(resolvedName);
        }

        // Strip {x:Type ...} wrapper
        if (value.StartsWith("{", StringComparison.Ordinal))
        {
            // e.g. "{x:Type local:RecipeFileItem}"
            var inner = value.TrimStart('{').TrimEnd('}').Trim();
            // Remove "x:Type " prefix
            var spaceIdx = inner.IndexOf(' ');
            if (spaceIdx >= 0)
                value = inner.Substring(spaceIdx + 1).Trim();
            else
                return null;
        }

        // value is now "prefix:TypeName" or just "TypeName"
        string prefix;
        string typeName;
        var colonIdx = value.IndexOf(':');
        if (colonIdx >= 0)
        {
            prefix = value.Substring(0, colonIdx);
            typeName = value.Substring(colonIdx + 1);
        }
        else
        {
            // No prefix — cannot resolve without default clr-namespace
            return null;
        }

        if (!nsMappings.TryGetValue(prefix, out var clrNamespace))
            return null;

        var fullName = clrNamespace + "." + typeName;
        return compilation.GetTypeByMetadataName(fullName);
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
            // Only accept properties — fields are not valid WPF binding targets.
            var member = current.GetMembers(name)
                .OfType<IPropertySymbol>()
                .FirstOrDefault();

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
            _ => null,
        };
    }
}
