using BindGuard.Analyzers;

namespace BindGuard.Analyzers.Tests;

public class ConventionResolverTests
{
    [Theory]
    [InlineData("MyApp.Views.MainView", "MyApp.ViewModels.MainViewModel")]
    [InlineData("MyApp.Views.SettingsLeftPane", "MyApp.ViewModels.SettingsLeftPaneViewModel")]
    [InlineData("MyApp.Feature.Views.RecipeView", "MyApp.Feature.ViewModels.RecipeViewModel")]
    public void ResolveViewModelName_ConventionPatterns(string xClass, string expected)
    {
        Assert.Equal(expected, ConventionResolver.ResolveViewModelName(xClass));
    }
}
