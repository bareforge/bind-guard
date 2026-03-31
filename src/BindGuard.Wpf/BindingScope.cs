using System.Windows;
using BindGuard.Wpf.Runtime;

namespace BindGuard.Wpf;

public class BindingScope
{
    private readonly FrameworkElement _root;
    private readonly BindingErrorCollector _collector;

    public BindingScope(FrameworkElement root, BindingErrorCollector collector)
    {
        _root = root;
        _collector = collector;
    }

    /// <summary>バインディングエラーが0件であることを検証</summary>
    public void AssertNoBindingErrors()
    {
        if (_collector.Errors.Any())
        {
            var messages = string.Join("\n", _collector.Errors.Select(e => e.RawMessage));
            throw new BindGuardRuntimeException($"Binding errors detected:\n{messages}");
        }
    }

    /// <summary>名前で要素を検索して値を取得</summary>
    public object? GetBoundValue(string elementName, DependencyProperty dp)
    {
        var element = _root.FindName(elementName) as DependencyObject;
        return element?.GetValue(dp);
    }
}
