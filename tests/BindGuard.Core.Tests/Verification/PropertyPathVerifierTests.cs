using BindGuard.Tests.TestFixtures;
using BindGuard.Verification;

namespace BindGuard.Tests.Verification;

public class PropertyPathVerifierTests
{
    [Fact]
    public void Verify_ExistingProperty_ReturnsValid()
    {
        var verifier = new PropertyPathVerifier();
        var result = verifier.Verify(typeof(SimpleViewModel), "Name");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Verify_MissingProperty_ReturnsInvalid()
    {
        var verifier = new PropertyPathVerifier();
        var result = verifier.Verify(typeof(SimpleViewModel), "NonExistent");
        Assert.False(result.IsValid);
        Assert.Contains("NonExistent", result.ErrorMessage);
    }

    [Fact]
    public void Verify_GeneratedCommand_ReturnsValid()
    {
        var verifier = new PropertyPathVerifier();
        var result = verifier.Verify(typeof(SimpleViewModel), "SaveCommand");
        Assert.True(result.IsValid);
    }
}
