using System.Windows;
using BindGuard.Wpf.Runtime;

namespace BindGuard.Wpf;

public static class BindGuardRuntime
{
    /// <summary>Mode 2: オフスクリーンWindowでバインディングを評価</summary>
    public static BindingEvaluationResult Evaluate<TView>(
        object dataContext,
        Action<BindingScope>? assertions = null)
        where TView : FrameworkElement, new()
    {
        using var window = new OffScreenWindow();
        return window.Evaluate<TView>(dataContext, assertions);
    }

    /// <summary>Mode 2: MTAスレッドから呼べるラッパー</summary>
    public static BindingEvaluationResult EvaluateOnSta<TView>(
        object dataContext,
        Action<BindingScope>? assertions = null)
        where TView : FrameworkElement, new()
    {
        return StaThreadRunner.Run(() => Evaluate<TView>(dataContext, assertions));
    }
}
