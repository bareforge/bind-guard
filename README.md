# Pane — WPF XAML Binding Testing Framework

Test your WPF XAML bindings without showing a window.

## Quick Start

### Mode 1: Static Analysis (CI-friendly, no WPF runtime)

Verifies that binding paths in XAML correspond to actual ViewModel properties.

```csharp
[Fact]
public void MyView_AllBindingsValid()
{
    PaneAssert.ForXaml("Views/MyView.xaml")
        .WithViewModel<MyViewModel>()
        .Verify();
}
```

### Mode 2: Runtime Evaluation (Windows only)

Uses an off-screen window to fully evaluate bindings and catch runtime errors.

```csharp
[PaneFact]  // Runs on STA thread with WPF Application context
public void MyView_NoBindingErrors()
{
    var vm = new MyViewModel();
    PaneRuntime.Evaluate<MyView>(vm, scope =>
    {
        scope.AssertNoBindingErrors();
    });
}
```

### Auto-generate Tests

```bash
pane-gen --project MyWpfApp --output MyWpfApp.Tests/Generated --assembly MyWpfApp/bin/Debug/net9.0-windows/MyWpfApp.dll
```

## Packages

| Package | Description |
|---------|-------------|
| `Pane.Core` | Static analysis engine (Mode 1). No WPF dependency. Cross-platform. |
| `Pane.Wpf` | Runtime evaluation (Mode 2). Requires Windows + WPF. |
| `Pane.Xunit` | xUnit integration (`[PaneFact]`, `[PaneTheory]`). |
| `Pane.Testing` | Meta-package: includes Core + Wpf + Xunit. Windows only. |
| `Pane.Generator` | CLI tool (`pane-gen`) for test auto-generation. |

> **Tip:** For cross-platform static analysis (Mode 1), `Pane.Core` alone is sufficient. `Pane.Testing` is a Windows-only convenience package that bundles all three libraries.

## Why Pane?

WPF data bindings fail silently at runtime. A renamed ViewModel property won't cause a build error — you'll only notice when the UI stops working.

Pane catches these issues:
- **Static Analysis**: Fast, catches property name mismatches
- **Runtime Evaluation**: Catches type mismatches, converter errors, binding failures

## License

MIT
