namespace BindGuard.Analyzers;

/// <summary>Convention-based ViewModel name resolution from x:Class.</summary>
internal static class ConventionResolver
{
    /// <summary>
    /// Resolves the ViewModel fully-qualified name from the View's x:Class.
    /// Convention: ".Views." -> ".ViewModels.", append "ViewModel" suffix.
    /// </summary>
    internal static string ResolveViewModelName(string xClass)
    {
        var vmName = xClass.Replace(".Views.", ".ViewModels.");

        if (vmName.EndsWith("ViewModel"))
            return vmName;

        // "MainView" -> "MainViewModel", "SettingsLeftPane" -> "SettingsLeftPaneViewModel"
        if (vmName.EndsWith("View"))
            return vmName + "Model";

        return vmName + "ViewModel";
    }
}
