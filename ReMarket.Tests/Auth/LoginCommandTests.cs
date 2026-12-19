using FluentAssertions;
using Moq;
using ReMarket.Application.Auth;
using ReMarket.Infrastructure.Auth;
using ReMarket.Tests.Support;

namespace ReMarket.Tests.Auth;

public class LoginCommandTests
{
    private static readonly ManualClock Clock = new(new DateTimeOffset(2026, 12, 19, 8, 0, 0, TimeSpan.Zero));

    private static (LoginCommandHandler handler, InMemoryRefreshTokenStore store) Build(bool passwordOk)
    {
        var account = TestAccounts.Student();

        var repo = new Mock<IAccountRepository>();
        repo.Setup(r => r.FindByEmailAsync(account.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify(It.IsAny<string>(), "salt:hash")).Returns(passwordOk);

        var tokens = new Mock<ITokenService>();
        tokens.Setup(t => t.ExpiresInSeconds).Returns(3600);
        tokens.Setup(t => t.RefreshTokenDays).Returns(7);
        tokens.Setup(t => t.GenerateAccessToken(account)).Returns("jwt-token");

        var store = new InMemoryRefreshTokenStore();
        return (new LoginCommandHandler(repo.Object, hasher.Object, tokens.Object, store, Clock), store);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsToken()
    {
        var (handler, _) = Build(passwordOk: true);

        var result = await handler.HandleAsync(new LoginCommand("student@remarket.local", "pw"));

        result.AccessToken.Should().Be("jwt-token");
        result.RefreshToken.Should().NotBeNullOrWhiteSpace();
        result.ExpiresIn.Should().Be(3600);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ThrowsUnauthorized()
    {
        var (handler, store) = Build(passwordOk: false);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.HandleAsync(new LoginCommand("student@remarket.local", "wrong")));
        store.Tokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Login_StoresOnlyHashOfRefreshToken()
    {
        var (handler, store) = Build(passwordOk: true);

        var result = await handler.HandleAsync(new LoginCommand("student@remarket.local", "pw"));

        var saved = store.Tokens.Should().ContainSingle().Subject;
        saved.TokenHash.Should().NotBe(result.RefreshToken);
        saved.TokenHash.Should().Be(RefreshTokens.Hash(result.RefreshToken));
    }

    [Fact]
    public void Argon2Hasher_VerifyValidAndInvalidPassword_WorksWithUniqueSalts()
    {
        var hasher = new Argon2PasswordHasher();
        var hash = hasher.Hash("Student@123");

        hasher.Verify("Student@123", hash).Should().BeTrue();
        hasher.Verify("Wrong@123", hash).Should().BeFalse();
        hash.Should().NotBe(hasher.Hash("Student@123"));
    }
}
