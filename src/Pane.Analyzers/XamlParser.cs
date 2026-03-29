using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Pane.Analyzers;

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

                var lineInfo = (IXmlLineInfo)element;
                var lineNumber = lineInfo.HasLineInfo() ? lineInfo.LineNumber : 0;

                bindings.Add(new BindingEntry(
                    path!,
                    !IsInsideNonVmContext(element),
                    lineNumber));
            }
        }

        return bindings;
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
}

/// <summary>Represents a binding entry extracted from XAML.</summary>
internal sealed class BindingEntry
{
    public BindingEntry(string path, bool isRootVmTarget, int lineNumber)
    {
        Path = path;
        IsRootVmTarget = isRootVmTarget;
        LineNumber = lineNumber;
    }

    public string Path { get; }
    public bool IsRootVmTarget { get; }
    public int LineNumber { get; }
}
