using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace BindGuard.Analyzers;

/// <summary>Lightweight XAML parser for extracting x:Class and Binding paths.</summary>
internal static class XamlParser
{
    /// <summary>Extracts the x:Class attribute value from XAML content.</summary>
    internal static string? ExtractXClass(string xamlContent)
    {
        var doc = XDocument.Parse(xamlContent);
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        return doc.Root?.Attribute(x + "Class")?.Value;
    }

    /// <summary>Extracts all Binding paths from XAML content.</summary>
    internal static List<BindingEntry> ExtractBindings(string xamlContent)
    {
        var doc = XDocument.Parse(xamlContent, LoadOptions.SetLineInfo);
        var bindings = new List<BindingEntry>();

        foreach (var element in doc.Descendants())
        {
            foreach (var attr in element.Attributes())
            {
                var value = attr.Value;
                if (!value.StartsWith("{Binding", StringComparison.Ordinal))
                    continue;

                var path = ExtractBindingPath(value);
                if (path == null || path.Length == 0)
                    continue;

                var lineInfo = (IXmlLineInfo)attr;
                var lineNumber = lineInfo.HasLineInfo() ? lineInfo.LineNumber : 0;
                // LinePosition points to the attribute name start; offset past 'Name="' to the binding expression
                var columnNumber = lineInfo.HasLineInfo()
                    ? lineInfo.LinePosition + attr.Name.LocalName.Length + 2  // +2 for '="'
                    : 0;

                // Bindings that explicitly set RelativeSource, ElementName, or Source=
                // target a non-VM object and should not be verified against any VM type.
                var isNonVmBinding = value.IndexOf("RelativeSource", StringComparison.Ordinal) >= 0
                    || value.IndexOf("ElementName", StringComparison.Ordinal) >= 0
                    || value.IndexOf("Source=", StringComparison.Ordinal) >= 0;

                var isNonVm = IsInsideNonVmContext(element);
                string? dataTemplateDataType = null;
                // Only resolve DataTemplate DataType for bindings that actually target DataContext
                if (isNonVm && !isNonVmBinding)
                {
                    dataTemplateDataType = FindDataTemplateDataType(element);
                }

                var converterKey = ExtractConverterKey(value);

                bindings.Add(new BindingEntry(
                    path!,
                    !isNonVmBinding && (!isNonVm || dataTemplateDataType != null),
                    lineNumber,
                    columnNumber,
                    value.Length,
                    dataTemplateDataType,
                    converterKey));
            }
        }

        return bindings;
    }

    /// <summary>Finds the DataType attribute on the nearest DataTemplate ancestor and resolves the prefix using in-scope namespaces.</summary>
    private static string? FindDataTemplateDataType(XElement element)
    {
        var current = element;
        while (current != null)
        {
            var localName = current.Name.LocalName;
            if (localName == "DataTemplate" || localName == "HierarchicalDataTemplate")
            {
                var dataTypeAttr = current.Attribute("DataType");
                if (dataTypeAttr != null)
                {
                    // Resolve the DataType prefix using in-scope namespaces from the DataTemplate element
                    return ResolveDataTypePrefix(dataTypeAttr.Value, current);
                }
            }
            current = current.Parent;
        }
        return null;
    }

    /// <summary>
    /// Resolves a DataType value by replacing the xmlns prefix with a clr-namespace prefix
    /// using in-scope namespace declarations from the element (walking ancestors).
    /// This ensures namespaces declared on non-root elements are also found.
    /// </summary>
    private static string ResolveDataTypePrefix(string dataTypeValue, XElement contextElement)
    {
        var value = dataTypeValue.Trim();

        // Strip {x:Type ...} wrapper to get the inner type reference
        string typeRef;
        if (value.StartsWith("{", StringComparison.Ordinal))
        {
            var inner = value.TrimStart('{').TrimEnd('}').Trim();
            var spaceIdx = inner.IndexOf(' ');
            if (spaceIdx >= 0)
                typeRef = inner.Substring(spaceIdx + 1).Trim();
            else
                return dataTypeValue; // Can't parse, return as-is
        }
        else
        {
            typeRef = value;
        }

        // typeRef is now "prefix:TypeName" or just "TypeName"
        var colonIdx = typeRef.IndexOf(':');
        if (colonIdx < 0)
            return dataTypeValue; // No prefix, return as-is

        var prefix = typeRef.Substring(0, colonIdx);
        var typeName = typeRef.Substring(colonIdx + 1);

        // Use XElement.GetNamespaceOfPrefix to walk up ancestors and find the namespace declaration
        var ns = contextElement.GetNamespaceOfPrefix(prefix);
        if (ns == null)
            return dataTypeValue; // Prefix not resolved, return as-is

        var nsValue = ns.NamespaceName;
        if (nsValue.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            var clrNs = nsValue.Substring("clr-namespace:".Length);
            var semiIndex = clrNs.IndexOf(';');
            if (semiIndex >= 0)
                clrNs = clrNs.Substring(0, semiIndex);

            // Return as a synthetic "resolved:Namespace.TypeName" form
            // that ResolveDataType can handle
            return "resolved:" + clrNs + "." + typeName;
        }

        return dataTypeValue; // Not a clr-namespace, return as-is
    }

    /// <summary>Extracts xmlns prefix-to-clr-namespace mappings from XAML content.</summary>
    internal static Dictionary<string, string> ExtractNamespaceMappings(string xamlContent)
    {
        var doc = XDocument.Parse(xamlContent);
        var mappings = new Dictionary<string, string>(StringComparer.Ordinal);

        if (doc.Root == null)
            return mappings;

        foreach (var attr in doc.Root.Attributes())
        {
            if (attr.IsNamespaceDeclaration && attr.Name.Namespace == XNamespace.Xmlns)
            {
                var prefix = attr.Name.LocalName;
                var value = attr.Value;
                // clr-namespace:MyApp.Models;assembly=MyApp
                if (value.StartsWith("clr-namespace:", StringComparison.Ordinal))
                {
                    var ns = value.Substring("clr-namespace:".Length);
                    var semiIndex = ns.IndexOf(';');
                    if (semiIndex >= 0)
                        ns = ns.Substring(0, semiIndex);
                    mappings[prefix] = ns;
                }
            }
        }

        return mappings;
    }

    /// <summary>DataTemplate-like elements where DataContext is not the root VM.</summary>
    private static readonly HashSet<string> NonVmContextElements = new HashSet<string>(StringComparer.Ordinal)
    {
        "DataTemplate", "ItemTemplate", "HierarchicalDataTemplate",
        "CellTemplate", "CellEditingTemplate", "HeaderTemplate",
        "ContentTemplate", "ItemContainerStyle",
        "Setter",
        "GridViewColumn",
        "DataGridTextColumn", "DataGridCheckBoxColumn", "DataGridComboBoxColumn",
        "DataGridHyperlinkColumn", "DataGridTemplateColumn",
        // Style内のDataTrigger/Triggerバインディングは適用先要素のDataContextに解決される
        "Style",
        "DataTrigger", "MultiDataTrigger",
    };

    /// <summary>Checks if an element is inside a non-VM context (DataTemplate, Setter, etc.).</summary>
    private static bool IsInsideNonVmContext(XElement element)
    {
        var current = element;
        while (current != null)
        {
            var localName = current.Name.LocalName;
            if (NonVmContextElements.Contains(localName))
                return true;
            if (localName.Contains("."))
            {
                var suffix = localName.Substring(localName.LastIndexOf('.') + 1);
                if (NonVmContextElements.Contains(suffix))
                    return true;
            }
            current = current.Parent;
        }
        return false;
    }

    /// <summary>Extracts the d:DataContext attribute value from the root element.</summary>
    internal static string? ExtractDesignDataContext(string xamlContent)
    {
        var doc = XDocument.Parse(xamlContent);
        XNamespace d = "http://schemas.microsoft.com/expression/blend/2008";
        return doc.Root?.Attribute(d + "DataContext")?.Value;
    }

    /// <summary>
    /// Parses "{d:DesignInstance Type=prefix:TypeName}" and returns the prefix and type name.
    /// Returns null if the value doesn't match the expected pattern.
    /// </summary>
    internal static (string? prefix, string typeName)? ParseDesignInstanceType(string designDcValue)
    {
        // Match patterns like:
        // {d:DesignInstance Type=vm:MainViewModel}
        // {d:DesignInstance Type=vm:MainViewModel, IsDesignTimeCreatable=True}
        var value = designDcValue.Trim();
        if (!value.StartsWith("{", StringComparison.Ordinal))
            return null;

        var inner = value.TrimStart('{').TrimEnd('}').Trim();

        // Remove "d:DesignInstance" prefix
        const string diPrefix = "d:DesignInstance";
        if (!inner.StartsWith(diPrefix, StringComparison.Ordinal))
            return null;

        inner = inner.Substring(diPrefix.Length).Trim();

        // Find Type= parameter
        var parts = inner.Split(',');
        string? typeValue = null;
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (trimmed.StartsWith("Type=", StringComparison.Ordinal))
            {
                typeValue = trimmed.Substring("Type=".Length).Trim();
                break;
            }
            // First positional argument (no '=' means it's the type)
            if (!trimmed.Contains("=") && typeValue == null)
            {
                typeValue = trimmed;
            }
        }

        if (typeValue == null)
            return null;

        // Parse "prefix:TypeName" or just "TypeName"
        var colonIdx = typeValue.IndexOf(':');
        if (colonIdx >= 0)
        {
            var prefix = typeValue.Substring(0, colonIdx);
            var typeName = typeValue.Substring(colonIdx + 1);
            return (prefix, typeName);
        }

        return (null, typeValue);
    }

    /// <summary>
    /// Extracts resource keys (x:Key values) from a XAML file's resource sections.
    /// Used to build a resource key set for converter verification.
    /// </summary>
    internal static List<string> ExtractResourceKeys(string xamlContent)
    {
        var doc = XDocument.Parse(xamlContent);
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var keys = new List<string>();

        foreach (var element in doc.Descendants())
        {
            var keyAttr = element.Attribute(x + "Key");
            if (keyAttr != null)
                keys.Add(keyAttr.Value);
        }

        return keys;
    }

    /// <summary>Parses binding path from markup extension syntax.</summary>
    private static string? ExtractBindingPath(string markup)
    {
        // {Binding Path=Foo.Bar} or {Binding Foo.Bar}
        // Remove the outer braces and "Binding" keyword
        var inner = markup.Trim();
        if (inner.StartsWith("{", StringComparison.Ordinal))
            inner = inner.Substring(1);
        if (inner.EndsWith("}", StringComparison.Ordinal))
            inner = inner.Substring(0, inner.Length - 1);
        inner = inner.Trim();

        if (!inner.StartsWith("Binding", StringComparison.Ordinal))
            return null;

        inner = inner.Substring("Binding".Length).Trim();
        if (string.IsNullOrEmpty(inner))
            return null;

        // Split by comma to get individual properties
        var parts = inner.Split(',');
        foreach (var part in parts)
        {
            var trimmed = part.Trim();

            // Path=Foo form
            if (trimmed.StartsWith("Path=", StringComparison.Ordinal))
                return trimmed.Substring("Path=".Length).Trim();
        }

        // First positional argument (no '=' in first part means it's the path)
        var firstPart = parts[0].Trim();
        if (!firstPart.Contains("="))
            return firstPart;

        return null;
    }

    /// <summary>Extracts the Converter StaticResource key from a binding markup extension.</summary>
    internal static string? ExtractConverterKey(string markup)
    {
        var inner = markup.Trim();
        if (inner.StartsWith("{", StringComparison.Ordinal))
            inner = inner.Substring(1);
        if (inner.EndsWith("}", StringComparison.Ordinal))
            inner = inner.Substring(0, inner.Length - 1);
        inner = inner.Trim();

        if (!inner.StartsWith("Binding", StringComparison.Ordinal))
            return null;

        inner = inner.Substring("Binding".Length).Trim();
        if (string.IsNullOrEmpty(inner))
            return null;

        var parts = inner.Split(',');
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (trimmed.StartsWith("Converter=", StringComparison.Ordinal))
            {
                var converterValue = trimmed.Substring("Converter=".Length).Trim();
                // Extract StaticResource key: {StaticResource FooConverter}
                if (converterValue.StartsWith("{StaticResource", StringComparison.Ordinal))
                {
                    var srInner = converterValue.TrimStart('{').TrimEnd('}').Trim();
                    var spaceIdx = srInner.IndexOf(' ');
                    if (spaceIdx >= 0)
                    {
                        var key = srInner.Substring(spaceIdx + 1).Trim();
                        // Handle {StaticResource ResourceKey=Foo} syntax
                        if (key.StartsWith("ResourceKey=", StringComparison.Ordinal))
                            key = key.Substring("ResourceKey=".Length).Trim();
                        return key;
                    }
                }
            }
        }

        return null;
    }
}

/// <summary>Represents a binding entry extracted from XAML.</summary>
internal sealed class BindingEntry
{
    public BindingEntry(string path, bool isRootVmTarget, int lineNumber, int columnNumber, int length, string? dataTemplateDataType, string? converterResourceKey = null)
    {
        Path = path;
        IsRootVmTarget = isRootVmTarget;
        LineNumber = lineNumber;
        ColumnNumber = columnNumber;
        Length = length;
        DataTemplateDataType = dataTemplateDataType;
        ConverterResourceKey = converterResourceKey;
    }

    public string Path { get; }
    public bool IsRootVmTarget { get; }
    public int LineNumber { get; }          // 1-based
    public int ColumnNumber { get; }        // 1-based
    public int Length { get; }              // binding expression length
    public string? DataTemplateDataType { get; }  // e.g. "local:RecipeFileItem"
    public string? ConverterResourceKey { get; }  // e.g. "BoolToVisibilityConverter"
}
