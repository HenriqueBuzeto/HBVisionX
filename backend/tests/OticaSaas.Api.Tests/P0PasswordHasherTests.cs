using OticaSaas.Api.Common;
using Xunit;
namespace OticaSaas.Api.Tests;
public sealed class P0PasswordHasherTests
{
    [Fact] public void PasswordVerificationRejectsPlaintextAndInvalidHash()
    {
        Assert.False(PasswordHasher.Verify("secret","secret"));
        Assert.False(PasswordHasher.Verify("$2b$invalid","$2b$invalid"));
        var hash=PasswordHasher.Hash("Test-only-password");
        Assert.True(PasswordHasher.Verify("Test-only-password",hash));
        Assert.False(PasswordHasher.Verify("wrong",hash));
    }
}
