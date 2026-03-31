using BindGuard.Parsing;
using BindGuard.Tests.TestFixtures;
using BindGuard.Verification;

namespace BindGuard.Tests.Verification;

public class AncestorBindingVerifierTests
{
    private readonly AncestorBindingVerifier _verifier = new();

    [Fact]
    public void Verify_ValidAncestorPath_ReturnsValid()
    {
        var binding = new BindingInfo
        {
            Path = "DataContext.ParentTitle",
            RelativeSource = "{RelativeSource AncestorType=UserControl}",
            RelativeSourceDetail = new RelativeSourceInfo { AncestorType = "UserControl", Mode = "FindAncestor" },
            SourceElement = "TextBlock",
            TargetProperty = "Text",
        };

        var result = _verifier.Verify(typeof(ParentViewModel), binding);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Verify_InvalidAncestorPath_ReturnsInvalid()
    {
        var binding = new BindingInfo
        {
            Path = "DataContext.NonExistent",
            RelativeSource = "{RelativeSource AncestorType=UserControl}",
            RelativeSourceDetail = new RelativeSourceInfo { AncestorType = "UserControl", Mode = "FindAncestor" },
            SourceElement = "TextBlock",
            TargetProperty = "Text",
        };

        var result = _verifier.Verify(typeof(ParentViewModel), binding);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Verify_AncestorCommand_ReturnsValid()
    {
        var binding = new BindingInfo
        {
            Path = "DataContext.SaveCommand",
            RelativeSource = "{RelativeSource AncestorType=UserControl}",
            RelativeSourceDetail = new RelativeSourceInfo { AncestorType = "UserControl", Mode = "FindAncestor" },
            SourceElement = "Button",
            TargetProperty = "Command",
        };

        var result = _verifier.Verify(typeof(ParentViewModel), binding);
        Assert.True(result.IsValid);
    }
}
