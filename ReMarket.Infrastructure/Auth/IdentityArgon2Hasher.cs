using Microsoft.AspNetCore.Identity;
using ReMarket.Infrastructure.Persistence;
using AppHasher = ReMarket.Application.Auth.IPasswordHasher;

namespace ReMarket.Infrastructure.Auth;

public class IdentityArgon2Hasher(AppHasher hasher) : IPasswordHasher<AppUser>
{
    public string HashPassword(AppUser user, string password) => hasher.Hash(password);

    public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword) =>
        hasher.Verify(providedPassword, hashedPassword)
            ? PasswordVerificationResult.Success
            : PasswordVerificationResult.Failed;
}
