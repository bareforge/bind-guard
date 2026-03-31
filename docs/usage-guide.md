# BindGuard Usage Guide

**[日本語](usage-guide.ja.md)** | English

## Installation

### Analyzer (zero-config, recommended)

```xml
<PackageReference Include="BindGuard.Analyzers" Version="0.0.15" />
```

No further setup needed. XAML files are registered automatically via MSBuild targets.

### Runtime Evaluation Tests (Windows only)

```xml
<PackageReference Include="BindGuard.Wpf" Version="0.0.15" />
<PackageReference Include="BindGuard.Xunit" Version="0.0.15" />
```

---

## Analyzer (BG001–BG005)

The Roslyn Analyzer runs at build time with no test code required. Diagnostics appear in the IDE Error List and `dotnet build` output.

### Diagnostic Rules

| Rule | Severity | Description |
|------|----------|-------------|
| BG001 | Warning | Binding property not found on ViewModel |
| BG002 | Warning | Command not found on ViewModel |
| BG003 | Info | Binding in non-VM context (skipped) |
| BG004 | Info | ViewModel type not resolved |
| BG005 | Warning | Converter resource not found |

### How It Works

1. MSBuild targets automatically register all `<Page>` and `<ApplicationDefinition>` XAML files as `AdditionalFiles` for the analyzer
2. The analyzer parses each XAML file, extracts `{Binding}` expressions, and resolves the ViewModel type
3. Each binding path is verified against the ViewModel via reflection
4. Diagnostics are reported with precise line/column locations

### ViewModel Resolution

The analyzer resolves ViewModels automatically:

1. **DesignInstance** — `d:DataContext="{d:DesignInstance Type=vm:MyViewModel}"` takes priority
2. **Convention** — Falls back to naming convention: `.Views.MyView` → `.ViewModels.MyViewModel`

If both fail, BG004 (info-level) is emitted and the file is skipped.

---

## Runtime Evaluation (BindGuardRuntime)

Creates an off-screen WPF window to fully evaluate bindings, catching type mismatches and converter errors that static analysis cannot detect.

### Basic Usage

```csharp
[BindGuardFact]  // Runs on STA thread with WPF Application context
public void MyView_NoBindingErrors()
{
    var vm = new MyViewModel();
    BindGuardRuntime.Evaluate<MyView>(vm, scope =>
    {
        scope.AssertNoBindingErrors();
    });
}
```

### From Non-STA Threads

```csharp
BindGuardRuntime.EvaluateOnSta<MyView>(vm, scope =>
{
    scope.AssertNoBindingErrors();
});
```

### xUnit Attributes

| Attribute | Description |
|-----------|-------------|
| `[BindGuardFact]` | Like `[Fact]` but runs on STA thread with WPF Application context |
| `[BindGuardTheory]` | Like `[Theory]` but runs on STA thread with WPF Application context |

---

## What Gets Verified

| Pattern | Example | Verification |
|---------|---------|-------------|
| Property binding | `{Binding Name}` | Property exists on ViewModel |
| Nested path | `{Binding Navigation.CurrentPath}` | Each segment exists in the type chain |
| Command binding | `{Binding SaveCommand}` | ICommand property or `[RelayCommand]` method exists |
| Empty path | `{Binding}`, `{Binding Path=.}` | DataContext reference — always valid |
| Converter | `Converter={StaticResource MyConv}` | Resource key exists and resolves to IValueConverter |
| MultiBinding | `<MultiBinding>` children | Each child `<Binding>` verified individually |

## What Gets Skipped

| Pattern | Reason |
|---------|--------|
| DataTemplate / ItemTemplate | DataContext is a collection item, not the ViewModel |
| DataTemplate with DataType | Verified against the DataType (not skipped) |
| Style / DataTrigger / MultiDataTrigger | Target type is statically unknown |
| Setter / GridViewColumn / DataGridColumn | Bound to ItemsSource element type |
| ElementName reference | References another UI element's property |
| RelativeSource (unregistered ancestor) | Ancestor DataContext unknown |
| TemplateBinding | Connects DPs within a ControlTemplate |
| Source= bindings | Explicit source object, not DataContext |

---

## Common Patterns

### View's Own DependencyProperty

```xml
<!-- Error: CommandBarMessage doesn't exist on the ViewModel -->
<TextBlock Text="{Binding CommandBarMessage}" />
```

BindGuard **correctly** reports this as an error. Fix with explicit source:

```xml
<!-- Fix: Use RelativeSource Self -->
<TextBlock Text="{Binding CommandBarMessage, RelativeSource={RelativeSource Self}}" />

<!-- Fix: Use ElementName -->
<TextBlock Text="{Binding CommandBarMessage, ElementName=MyUserControl}" />
```

Both fixes are automatically skipped by BindGuard.

---

## Test Project Setup

### Example Structure

```
MyApp.Tests/
  MyApp.Tests.csproj
  Bindings/
    MainWindowBindingTests.cs
    SettingsViewBindingTests.cs
```

### csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="BindGuard.Wpf" Version="0.0.15" />
    <PackageReference Include="BindGuard.Xunit" Version="0.0.15" />
    <PackageReference Include="xunit" Version="2.9.3" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MyApp\MyApp.csproj" />
  </ItemGroup>
</Project>
```

---

## Limitations

| Limitation | Description |
|------------|-------------|
| DataTemplate without DataType | Collection item type cannot be resolved statically |
| AncestorLevel | Cannot distinguish multiple ancestors of the same type |
| Dynamic DataContext | `DataContext = new Foo()` in code-behind is invisible to XAML analysis |
| Merged ResourceDictionary | Resources merged from external assemblies are not resolved (same-assembly resources are resolved automatically) |

---

## Dogfooding Insights

### Most false positives come from DataTemplate

Initial runs on large codebases may report many errors from DataTemplate / ItemTemplate / Style bindings. These are automatically skipped, yielding accurate results from the first run.

### Remaining errors are design improvements

Errors that BindGuard reports and does not skip are often genuine WPF design issues:

- **Implicit binding to View's own DP** → Should use `RelativeSource Self`
- **Property name typos** → Fix directly
- **Post-rename mismatches** → Fix directly

### The Analyzer covers most cases

The Analyzer alone catches the most common problem: property name mismatches. Runtime evaluation adds value for type mismatches and converter errors but has higher setup cost. Start with the Analyzer.
