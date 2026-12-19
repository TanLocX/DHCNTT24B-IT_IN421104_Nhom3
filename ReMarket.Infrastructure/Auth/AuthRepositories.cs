using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ReMarket.Application.Auth;
using ReMarket.Domain.Entities;
using ReMarket.Infrastructure.Persistence;

namespace ReMarket.Infrastructure.Auth;

public class AccountRepository(UserManager<AppUser> users) : IAccountRepository
{
    public async Task<Account?> FindByEmailAsync(string email, CancellationToken ct = default) =>
        await ToAccountAsync(await users.FindByEmailAsync(email));

    public async Task<Account?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        await ToAccountAsync(await users.FindByIdAsync(id.ToString()));

    public async Task<RegisterResult> CreateStudentAsync(
        string email, string password, string displayName, string studentCode, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = new AppUser
        {
            UserName = normalized,
            Email = normalized,
            DisplayName = displayName.Trim(),
            StudentCode = studentCode.Trim()
        };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
            return new RegisterResult(false, Errors: created.Errors.Select(e => e.Description).ToList());

        await users.AddToRoleAsync(user, Roles.Student);
        return new RegisterResult(true, UserId: user.Id);
    }

    private async Task<Account?> ToAccountAsync(AppUser? user)
    {
        if (user is null) return null;
        var roles = await users.GetRolesAsync(user);
        var claims = (await users.GetClaimsAsync(user)).Select(c => new UserClaim(c.Type, c.Value)).ToList();
        return new Account(user.Id, user.Email!, user.DisplayName, user.PasswordHash ?? "", roles.ToList(), claims);
    }
}

public class RefreshTokenStore(ReMarketDbContext db) : IRefreshTokenStore
{
    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken ct = default) =>
        db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public async Task AddAsync(RefreshToken token, CancellationToken ct = default) =>
        await db.RefreshTokens.AddAsync(token, ct);

    public async Task RevokeAllAsync(Guid userId, DateTime utcNow, CancellationToken ct = default)
    {
        var active = await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null).ToListAsync(ct);
        foreach (var t in active) t.Revoke(utcNow);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
