using Microsoft.AspNetCore.Identity;

namespace ReMarket.Infrastructure.Persistence;

public class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "";
    public string StudentCode { get; set; } = "";
}

public class AppRole : IdentityRole<Guid>
{
    public AppRole() { }
    public AppRole(string name) : base(name) { }
}
