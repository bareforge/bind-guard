# Changelog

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
