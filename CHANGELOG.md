# Changelog

## [0.0.15] - 2026-03-30

### Project Rename: Pane → BindGuard
- All packages renamed: `Pane.*` → `BindGuard.*`
- All namespaces renamed: `Pane` → `BindGuard`
- Repository renamed: `bareforge/pane` → `bareforge/bind-guard`
- Removed `Pane.Generator` (CLI tool) and `Pane.Testing` (meta-package)

### Roslyn Analyzer (BindGuard.Analyzers)

XAML binding verification as a Roslyn Analyzer — diagnostics appear directly in the IDE Error List and `dotnet build` output, with no test code required.

**Diagnostic Rules**
- BG001: Binding property not found on ViewModel
- BG002: Command not found on ViewModel (including [RelayCommand] support)
- BG003: Binding in non-VM context (skipped) — info-level
- BG004: ViewModel type not resolved — info-level
- BG005: Converter resource not found (StaticResource validation against App.xaml)

**ViewModel Resolution**
- `d:DesignInstance` DataContext takes priority over naming convention
- Convention fallback: `.Views.` → `.ViewModels.`, `View` → `ViewModel`
- Falls back to convention when DesignInstance type cannot be resolved

**Smart Context Detection**
- DataTemplate/HierarchicalDataTemplate with DataType: verified against DataType
- Style, DataTrigger, MultiDataTrigger: correctly skipped as non-VM context
- Setter, GridViewColumn, DataGridColumn variants: skipped
- RelativeSource, ElementName, Source= bindings: skipped

**Build Integration**
- AdditionalFiles auto-registration via MSBuild targets (WPF Page/ApplicationDefinition)
- NuGet package install: zero-config — just add PackageReference
- Precise line/column location for IDE navigation

### Validation
Dogfooded against a real WPF application (73 XAML files across 8 feature modules). False positive rate: 0%.

