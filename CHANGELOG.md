# Changelog

## [0.0.15] - 2026-03-29

### Roslyn Analyzer (Pane.Analyzers)

XAML binding verification as a Roslyn Analyzer — diagnostics appear directly in the IDE Error List and `dotnet build` output, with no test code required.

**Diagnostic Rules**
- PANE001: Binding property not found on ViewModel
- PANE002: Command not found on ViewModel (including [RelayCommand] support)
- PANE003: Binding in non-VM context (skipped) — info-level
- PANE004: ViewModel type not resolved — info-level
- PANE005: Converter resource not found (StaticResource validation against App.xaml)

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

## [0.1.0] - 2026-03-29

First public release.

### Features

**Static Analysis (Pane.Core)**
- XAML binding extraction from `{Binding}` markup syntax
- Property path verification against ViewModel types via reflection
- Converter verification (`Converter={StaticResource ...}` resolution)
- Command verification with `[RelayCommand]` support (CommunityToolkit.Mvvm)
- DataContext auto-resolution (DesignInstance, naming convention, explicit mapping)
- Project-wide scanning (`ProjectAnalyzer.ForProject()`)
- Merged resource dictionary support (App.xaml, Themes/, MergedDictionaries)
- Smart context detection: DataTemplate, Style, Setter, GridViewColumn, DataGridColumn bindings correctly skipped
- Fluent assertion API (`PaneAssert.ForXaml().WithViewModel<T>().Verify()`)
- Advanced binding patterns: RelativeSource, MultiBinding, TemplateBinding, nested property paths

**Runtime Evaluation (Pane.Wpf)**
- Off-screen window binding evaluation
- Binding error collection via PresentationTraceSources
- STA thread management

**xUnit Integration (Pane.Xunit)**
- `[PaneFact]` / `[PaneTheory]` attributes for STA thread execution

**CLI Generator (Pane.Generator)**
- `pane-gen` dotnet tool for auto-generating test stubs

**Packaging**
- `Pane.Testing` meta-package bundling Core + Wpf + Xunit

### Validation
Validated against a real WPF application (73 XAML, 8 feature modules). False positive rate: 0%.
