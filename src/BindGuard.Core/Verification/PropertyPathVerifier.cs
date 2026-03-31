using System.Reflection;
using BindGuard.Parsing;

namespace BindGuard.Verification;

/// <summary>プロパティパスがViewModel型に存在するか検証する</summary>
public class PropertyPathVerifier
{
    /// <summary>指定した型にプロパティパスが存在するか検証</summary>
    public VerificationResult Verify(Type viewModelType, string propertyPath)
    {
        // {Binding} や {Binding Path=.} は DataContext 自体を指す正当な構文 → 常に有効
        if (string.IsNullOrEmpty(propertyPath) || propertyPath == ".")
        {
            return new VerificationResult
            {
                PropertyPath = propertyPath,
                IsValid = true,
            };
        }

        var segments = propertyPath.Split('.');
        var currentType = viewModelType;

        foreach (var segment in segments)
        {
            var prop = currentType.GetProperty(segment, BindingFlags.Public | BindingFlags.Instance);
            if (prop is null)
            {
                return new VerificationResult
                {
                    PropertyPath = propertyPath,
                    IsValid = false,
                    ErrorMessage = $"Property '{segment}' not found on type '{currentType.Name}' (full path: '{propertyPath}')",
                };
            }
            currentType = prop.PropertyType;
        }

        return new VerificationResult
        {
            PropertyPath = propertyPath,
            IsValid = true,
        };
    }

    /// <summary>複数のバインディングを一括検証</summary>
    public IReadOnlyList<VerificationResult> VerifyAll(
        Type viewModelType,
        IEnumerable<BindingInfo> bindings,
        ConverterVerifier? converterVerifier = null,
        XamlResourceMap? resourceMap = null,
        Dictionary<string, Type>? ancestorContexts = null)
    {
        var results = new List<VerificationResult>();
        var commandVerifier = new CommandVerifier();
        var ancestorVerifier = new AncestorBindingVerifier();

        foreach (var binding in bindings)
        {
            // 祖先DataContextバインディングの検証
            // TODO: AncestorLevel は現在考慮されていない。同じ AncestorType に対して
            // 異なるレベルで異なる ViewModel を登録する仕組みが必要だが、複雑なため未実装。
            if (binding.IsAncestorDataContextBinding && ancestorContexts is not null)
            {
                var ancestorType = binding.RelativeSourceDetail!.AncestorType!;
                if (!ancestorContexts.TryGetValue(ancestorType, out var ancestorVmType))
                {
                    // Normalize: try matching just the last segment after ':' or '.'
                    // so that "local:UserControl" or "System.Windows.Controls.UserControl" matches "UserControl"
                    var normalized = ancestorType;
                    if (normalized.Contains(':'))
                        normalized = normalized[(normalized.LastIndexOf(':') + 1)..];
                    if (normalized.Contains('.'))
                        normalized = normalized[(normalized.LastIndexOf('.') + 1)..];

                    ancestorContexts.TryGetValue(normalized, out ancestorVmType);
                }
                if (ancestorVmType is not null)
                {
                    var result = ancestorVerifier.Verify(ancestorVmType, binding);
                    results.Add(result with
                    {
                        SourceElement = binding.SourceElement,
                        TargetProperty = binding.TargetProperty,
                        LineNumber = binding.LineNumber,
                    });
                    continue;
                }
            }

            if (!binding.IsRootVmValidationTarget)
            {
                results.Add(new VerificationResult
                {
                    PropertyPath = binding.Path,
                    IsValid = true,
                    IsSkipped = true,
                    SourceElement = binding.SourceElement,
                    TargetProperty = binding.TargetProperty,
                    LineNumber = binding.LineNumber,
                });
                continue;
            }

            // コマンドバインディングは専用検証
            VerificationResult verifyResult;
            if (binding.TargetProperty is "Command")
            {
                verifyResult = commandVerifier.VerifyCommand(viewModelType, binding.Path);
            }
            else
            {
                verifyResult = Verify(viewModelType, binding.Path);
            }

            results.Add(verifyResult with
            {
                SourceElement = binding.SourceElement,
                TargetProperty = binding.TargetProperty,
                LineNumber = binding.LineNumber,
            });

            // コンバーター検証（指定時）
            if (binding.ConverterKey is not null && converterVerifier is not null && resourceMap is not null)
            {
                var converterResult = converterVerifier.VerifyConverter(binding.ConverterKey, resourceMap);
                results.Add(converterResult with
                {
                    SourceElement = binding.SourceElement,
                    TargetProperty = binding.TargetProperty,
                    LineNumber = binding.LineNumber,
                });
            }
        }

        return results;
    }
}
