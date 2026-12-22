using Microsoft.AspNetCore.Authorization;
using ReMarket.Domain.Entities;

namespace ReMarket.API.Security;

public static class Policies
{
    public const string AdminOnly = "AdminOnly";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(AdminOnly, p => p.RequireRole(Roles.Admin));
    }
}
