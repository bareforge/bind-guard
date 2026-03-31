using System.Reflection;
using BindGuard.Parsing;

namespace BindGuard.Verification;

/// <summary>
/// ITypeResolver implementation that wraps PropertyPathVerifier, CommandVerifier, and ConverterVerifier
/// using runtime reflection.
/// </summary>
public class ReflectionTypeResolver : ITypeResolver
{
    private readonly Type _viewModelType;
    private readonly PropertyPathVerifier _propertyVerifier;
    private readonly CommandVerifier _commandVerifier;
    private readonly ConverterVerifier? _converterVerifier;
    private readonly XamlResourceMap? _resourceMap;

    /// <summary>Creates a resolver for the given ViewModel type.</summary>
    public ReflectionTypeResolver(
        Type viewModelType,
        IEnumerable<Assembly>? converterAssemblies = null,
        XamlResourceMap? resourceMap = null)
    {
        _viewModelType = viewModelType;
        _propertyVerifier = new PropertyPathVerifier();
        _commandVerifier = new CommandVerifier();
        _resourceMap = resourceMap;

        if (converterAssemblies is not null)
            _converterVerifier = new ConverterVerifier(converterAssemblies);
    }

    /// <inheritdoc />
    public bool HasProperty(string propertyPath)
    {
        var result = _propertyVerifier.Verify(_viewModelType, propertyPath);
        return result.IsValid;
    }

    /// <inheritdoc />
    public bool HasCommand(string commandName)
    {
        var result = _commandVerifier.VerifyCommand(_viewModelType, commandName);
        return result.IsValid;
    }

    /// <inheritdoc />
    public bool HasConverter(string converterKey)
    {
        if (_converterVerifier is null || _resourceMap is null)
            return false;

        var result = _converterVerifier.VerifyConverter(converterKey, _resourceMap);
        return result.IsValid;
    }
}
