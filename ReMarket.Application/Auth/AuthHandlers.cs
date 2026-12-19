using System.Security.Cryptography;
using System.Text;
using ReMarket.Domain.Entities;

namespace ReMarket.Application.Auth;

public record LoginCommand(string Email, string Password);
public record LoginResult(string AccessToken, string RefreshToken, int ExpiresIn, string TokenType = "Bearer");
public record RefreshCommand(string RefreshToken);

public static class RefreshTokens
{
    public static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public class LoginCommandHandler(
    IAccountRepository accounts,
    IPasswordHasher hasher,
    ITokenService tokens,
    IRefreshTokenStore refreshTokens,
    TimeProvider clock)
{
    public async Task<LoginResult> HandleAsync(LoginCommand command, CancellationToken ct = default)
    {
        var account = await accounts.FindByEmailAsync(command.Email.Trim().ToLowerInvariant(), ct);
        if (account is null || !hasher.Verify(command.Password, account.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        return await IssueAsync(account, tokens, refreshTokens, clock, ct);
    }

    internal static async Task<LoginResult> IssueAsync(
        Account account, ITokenService tokens, IRefreshTokenStore store, TimeProvider clock, CancellationToken ct)
    {
        var raw = RefreshTokens.NewToken();
        await store.AddAsync(
            RefreshToken.Create(account.Id, RefreshTokens.Hash(raw), clock.GetUtcNow().UtcDateTime,
                TimeSpan.FromDays(tokens.RefreshTokenDays)), ct);
        await store.SaveChangesAsync(ct);
        return new LoginResult(tokens.GenerateAccessToken(account), raw, tokens.ExpiresInSeconds);
    }
}

public class RefreshCommandHandler(
    IAccountRepository accounts,
    ITokenService tokens,
    IRefreshTokenStore store,
    TimeProvider clock)
{
    public async Task<LoginResult> HandleAsync(RefreshCommand command, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var stored = await store.FindByHashAsync(RefreshTokens.Hash(command.RefreshToken), ct)
            ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        if (stored.IsRevoked)
        {
            await store.RevokeAllAsync(stored.UserId, now, ct);
            await store.SaveChangesAsync(ct);
            throw new UnauthorizedAccessException("Refresh token has been revoked.");
        }
        if (stored.IsExpired(now))
            throw new UnauthorizedAccessException("Refresh token has expired.");

        var account = await accounts.FindByIdAsync(stored.UserId, ct)
            ?? throw new UnauthorizedAccessException("Account no longer exists.");

        stored.Revoke(now);
        return await LoginCommandHandler.IssueAsync(account, tokens, store, clock, ct);
    }

    public async Task LogoutAsync(RefreshCommand command, CancellationToken ct = default)
    {
        var stored = await store.FindByHashAsync(RefreshTokens.Hash(command.RefreshToken), ct);
        if (stored is null) return;
        stored.Revoke(clock.GetUtcNow().UtcDateTime);
        await store.SaveChangesAsync(ct);
    }
}
