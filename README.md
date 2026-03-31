# BindGuard — WPF Binding Verification Toolkit

**[日本語](README.ja.md)** | English

WPF data bindings break silently. BindGuard catches them at build time.

## The Problem

```
Rename a ViewModel property: Name → DisplayName
  → Build succeeds
  → Tests pass
  → Deploy
  → User reports "name field is blank"
```

WPF `{Binding}` expressions are invisible to the compiler. A typo, a rename, a deleted property — the build still passes. The broken binding silently fails at runtime, leaving the UI blank.

## The Solution

```
Rename a ViewModel property: Name → DisplayName
  → dotnet build emits BG001 warning
  → Fix the XAML
  → Done
```

BindGuard parses `{Binding}` expressions in XAML and verifies them against ViewModel types. Non-VM contexts (DataTemplate, Style, etc.) are automatically skipped. **False positive rate: 0%** (validated against a real WPF app — 73 XAML files across 8 feature modules).

## Quick Start: Analyzer (zero-config)

Add the NuGet package. No test code required.

```xml
<PackageReference Include="BindGuard.Analyzers" Version="0.0.15" />
```

Build your project — diagnostics appear in the IDE Error List and `dotnet build` output:

| Rule | Severity | Description |
|------|----------|-------------|
| BG001 | Warning | Binding property not found on ViewModel |
| BG002 | Warning | Command not found on ViewModel |
| BG003 | Info | Binding in non-VM context (skipped) |
| BG004 | Info | ViewModel type not resolved |
| BG005 | Warning | Converter resource not found |

ViewModel resolution is automatic:
1. `d:DesignInstance` if present
2. Naming convention fallback (`Views/FooView.xaml` → `ViewModels.FooViewModel`)

## Runtime Evaluation (Windows only)

Evaluates bindings in an off-screen window, catching type mismatches and converter errors that static analysis cannot detect:

```csharp
[BindGuardFact]
public void MyView_NoBindingErrors()
{
    var vm = new MyViewModel();
    BindGuardRuntime.Evaluate<MyView>(vm, scope =>
    {
        scope.AssertNoBindingErrors();
    });
}
```

```xml
<PackageReference Include="BindGuard.Wpf" Version="0.0.15" />
<PackageReference Include="BindGuard.Xunit" Version="0.0.15" />
```

## Packages

| Package | Description |
|---------|-------------|
| `BindGuard.Analyzers` | Roslyn Analyzer. Build-time diagnostics (BG001–005). Zero-config. |
| `BindGuard.Wpf` | Runtime evaluation. Requires Windows + WPF. |
| `BindGuard.Xunit` | xUnit integration (`[BindGuardFact]`, `[BindGuardTheory]`). |

## Comparison with Existing Tools

| Tool | Detects binding errors | When | CI | Cost |
|------|----------------------|------|-----|------|
| VS Output Window | At runtime only, easy to miss | Debug | No | Free |
| Snoop / WPF Inspector | During debugging sessions | Debug | No | Free |
| ReSharper / Rider | Partial property inspection | Edit | No | Paid |
| **BindGuard Analyzer** | **All XAML files at build time** | **Build** | **Yes** | **Free** |

## What Gets Verified

- Property bindings (`{Binding Name}`)
- Nested paths (`{Binding Navigation.CurrentPath}`)
- Commands (`{Binding SaveCommand}`, `[RelayCommand]` supported)
- Converters (`Converter={StaticResource ...}` existence check)
- MultiBinding child bindings

## What Gets Skipped

Bindings inside DataTemplate, Style, Setter, GridViewColumn, and DataGridColumn are automatically skipped, along with ElementName references and TemplateBinding — contexts where the DataContext is not the ViewModel.

See [Usage Guide](docs/usage-guide.md) for details.

## License

MIT
