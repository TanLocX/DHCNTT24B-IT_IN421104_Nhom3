using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ReMarket.Domain.Entities;
using ReMarket.Domain.Enums;

namespace ReMarket.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ReMarketDbContext db, UserManager<AppUser> users, RoleManager<AppRole> roles)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Users.AnyAsync()) return;

        foreach (var role in new[] { Roles.Admin, Roles.Student })
            await roles.CreateAsync(new AppRole(role));

        await CreateUserAsync(users, "admin@remarket.local", "System Admin", "ADMIN", "Admin@123", Roles.Admin);
        var seller = await CreateUserAsync(users, "seller@remarket.local", "Nguyen Van Ban", "SV001", "Student@123", Roles.Student);
        await CreateUserAsync(users, "buyer1@remarket.local", "Tran Thi Mua 1", "SV002", "Student@123", Roles.Student);
        await CreateUserAsync(users, "buyer2@remarket.local", "Le Van Mua 2", "SV003", "Student@123", Roles.Student);
        await CreateUserAsync(users, "buyer3@remarket.local", "Pham Thi Mua 3", "SV004", "Student@123", Roles.Student);

        var books = Category.Create("Books & Textbooks", "Course books and reference materials");
        var electronics = Category.Create("Electronics", "Laptops, calculators, cables and gadgets");
        var dorm = Category.Create("Dorm Essentials", "Fans, lamps, shelves and daily items");
        var study = Category.Create("Study Accessories", "Backpacks, boards and stationery");
        db.Categories.AddRange(books, electronics, dorm, study);

        db.Listings.AddRange(
            Listing.Create(seller.Id, books.Id, "Clean Architecture Book", "Used once, no highlights", 150_000m, ListingCondition.LikeNew, "Gate A - DTHU"),
            Listing.Create(seller.Id, electronics.Id, "Casio FX-580VN X", "Good battery, original case", 420_000m, ListingCondition.Good, "Library Lobby"),
            Listing.Create(seller.Id, dorm.Id, "USB Desk Lamp", "3 brightness levels", 85_000m, ListingCondition.Good, "Dorm Block B"));

        await db.SaveChangesAsync();
    }

    private static async Task<AppUser> CreateUserAsync(
        UserManager<AppUser> users, string email, string displayName, string studentCode, string password, string role)
    {
        var user = new AppUser
        {
            UserName = email, Email = email, DisplayName = displayName,
            StudentCode = studentCode, EmailConfirmed = true
        };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException("Seed failed: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(user, role);
        return user;
    }
}
