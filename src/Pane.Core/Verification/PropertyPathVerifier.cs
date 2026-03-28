using System.Reflection;
using Pane.Parsing;

namespace Pane.Verification;

/// <summary>プロパティパスがViewModel型に存在するか検証する</summary>
public class PropertyPathVerifier
{
    /// <summary>指定した型にプロパティパスが存在するか検証</summary>
    public VerificationResult Verify(Type viewModelType, string propertyPath)
    {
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
        XamlResourceMap? resourceMap = null)
    {
        var results = new List<VerificationResult>();
        var commandVerifier = new CommandVerifier();

        foreach (var binding in bindings)
        {
            if (!binding.IsDataContextBinding)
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
            VerificationResult result;
            if (binding.TargetProperty is "Command")
            {
                result = commandVerifier.VerifyCommand(viewModelType, binding.Path);
            }
            else
            {
                result = Verify(viewModelType, binding.Path);
            }

            results.Add(result with
            {
                SourceElement = binding.SourceElement,
                TargetProperty = binding.TargetProperty,
                LineNumber = binding.LineNumber,
            });

            // コンバーター検証（指定時）
            if (binding.ConverterKey is not null && converterVerifier is not null && resourceMap is not null)
            {
                results.Add(converterVerifier.VerifyConverter(binding.ConverterKey, resourceMap));
            }
        }

        return results;
    }
}
