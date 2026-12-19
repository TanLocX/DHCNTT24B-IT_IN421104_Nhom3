using ReMarket.Domain.Entities;

namespace ReMarket.Application.Auth;

public record UserClaim(string Type, string Value);

public record Account(
    Guid Id,
    string Email,
    string DisplayName,
    string PasswordHash,
    IReadOnlyList<string> Roles,
    IReadOnlyList<UserClaim> Claims);

public record RegisterResult(bool Succeeded, Guid? UserId = null, IReadOnlyList<string>? Errors = null);

public interface IAccountRepository
{
    Task<Account?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<Account?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<RegisterResult> CreateStudentAsync(string email, string password, string displayName, string studentCode, CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    int ExpiresInSeconds { get; }
    int RefreshTokenDays { get; }
    string GenerateAccessToken(Account account);
}

public interface IRefreshTokenStore
{
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken ct = default);
    Task AddAsync(RefreshToken token, CancellationToken ct = default);
    Task RevokeAllAsync(Guid userId, DateTime utcNow, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
