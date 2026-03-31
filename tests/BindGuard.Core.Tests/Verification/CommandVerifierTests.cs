using BindGuard.Tests.TestFixtures;
using BindGuard.Verification;

namespace BindGuard.Tests.Verification;

public class CommandVerifierTests
{
    [Fact]
    public void VerifyCommand_GeneratedCommand_ReturnsValid()
    {
        var verifier = new CommandVerifier();
        var result = verifier.VerifyCommand(typeof(SimpleViewModel), "SaveCommand");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void VerifyCommand_AsyncCommand_ReturnsValid()
    {
        var verifier = new CommandVerifier();
        // [RelayCommand] private async Task LoadAsync() → LoadCommand
        var result = verifier.VerifyCommand(typeof(SimpleViewModel), "LoadCommand");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void VerifyCommand_MissingCommand_ReturnsInvalid()
    {
        var verifier = new CommandVerifier();
        var result = verifier.VerifyCommand(typeof(SimpleViewModel), "DeleteCommand");
        Assert.False(result.IsValid);
    }
}
