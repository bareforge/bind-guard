namespace BindGuard.Verification;

/// <summary>
/// Abstracts type resolution for binding verification.
/// Enables future unification between BindGuard.Core (reflection) and BindGuard.Analyzers (Roslyn symbols).
/// </summary>
public interface ITypeResolver
{
    /// <summary>Checks if a property path (e.g. "Address.City") exists on the target type.</summary>
    bool HasProperty(string propertyPath);

    /// <summary>Checks if a command (e.g. "SaveCommand") exists on the target type.</summary>
    bool HasCommand(string commandName);

    /// <summary>Checks if a converter resource key exists in the resource map.</summary>
    bool HasConverter(string converterKey);
}
