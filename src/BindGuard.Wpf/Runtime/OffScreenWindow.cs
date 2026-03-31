using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace BindGuard.Wpf.Runtime;

public class OffScreenWindow : IDisposable
{
    private Window? _window;
    private readonly BindingErrorCollector _collector = new();

    /// <summary>非表示Windowを作成してコントロールをホストし、バインディングを評価する</summary>
    public BindingEvaluationResult Evaluate<TView>(object dataContext, Action<BindingScope>? assertions = null)
        where TView : FrameworkElement, new()
    {
        _collector.Clear();
        _collector.Start();

        try
        {
            _window = new Window
            {
                ShowInTaskbar = false,
                ShowActivated = false,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Opacity = 0,
                Width = 1,
                Height = 1,
                Top = -10000,
                Left = -10000,
            };

            var view = new TView();
            view.DataContext = dataContext;
            _window.Content = view;

            _window.Show();

            // レイアウトパスを強制実行
            view.Measure(new Size(800, 600));
            view.Arrange(new Rect(0, 0, 800, 600));
            view.UpdateLayout();

            // Dispatcherをフラッシュしてバインディング評価を完了させる
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

            // バインディングステータスからもエラーを収集
            CollectBindingStatusErrors(view);

            if (assertions is not null)
            {
                var scope = new BindingScope(view, _collector);
                assertions(scope);
            }

            return new BindingEvaluationResult
            {
                BindingErrors = _collector.Errors.ToList(),
                Success = !_collector.Errors.Any(),
            };
        }
        finally
        {
            _collector.Stop();
            _window?.Close();
            _window = null;
        }
    }

    /// <summary>ビジュアルツリーを走査してバインディングエラーを収集</summary>
    private void CollectBindingStatusErrors(DependencyObject root)
    {
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            var obj = queue.Dequeue();
            var localValueEnumerator = obj.GetLocalValueEnumerator();
            while (localValueEnumerator.MoveNext())
            {
                var entry = localValueEnumerator.Current;

                if (entry.Value is BindingExpression expr)
                {
                    CheckBindingExpression(expr);
                }
                else if (entry.Value?.GetType().Name == "MultiBindingExpression"
                         && entry.Value is MultiBindingExpression multiExpr)
                {
                    foreach (var inner in multiExpr.BindingExpressions.OfType<BindingExpression>())
                        CheckBindingExpression(inner);
                }
            }

            var childCount = VisualTreeHelper.GetChildrenCount(obj);
            for (var i = 0; i < childCount; i++)
                queue.Enqueue(VisualTreeHelper.GetChild(obj, i));
        }
    }

    private void CheckBindingExpression(BindingExpression expr)
    {
        if (expr.HasError || expr.Status == BindingStatus.PathError
            || expr.Status == BindingStatus.UpdateTargetError
            || expr.Status == BindingStatus.UpdateSourceError)
        {
            var path = expr.ParentBinding?.Path?.Path ?? "(self)";
            var error = new BindingError
            {
                RawMessage = expr.ValidationError?.ErrorContent?.ToString()
                    ?? $"Binding {expr.Status} on path '{path}'",
                PropertyPath = path,
                Severity = System.Diagnostics.TraceEventType.Error,
            };
            _collector.AddError(error);
        }
    }

    public void Dispose()
    {
        _window?.Close();
        _window = null;
    }
}
