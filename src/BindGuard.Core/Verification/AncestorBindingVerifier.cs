using BindGuard.Parsing;

namespace BindGuard.Verification;

/// <summary>祖先要素のDataContextバインディングを検証する</summary>
public class AncestorBindingVerifier
{
    private readonly PropertyPathVerifier _pathVerifier = new();
    private readonly CommandVerifier _commandVerifier = new();

    /// <summary>祖先DataContextバインディングを検証（DataContext.プレフィックスを除去してVM型で検証）</summary>
    public VerificationResult Verify(Type ancestorViewModelType, BindingInfo binding)
    {
        var path = binding.Path;

        // DataContext. プレフィックスを除去
        const string prefix = "DataContext.";
        if (path.StartsWith(prefix, StringComparison.Ordinal))
            path = path[prefix.Length..];

        if (binding.TargetProperty is "Command")
            return _commandVerifier.VerifyCommand(ancestorViewModelType, path);

        return _pathVerifier.Verify(ancestorViewModelType, path);
    }
}
