using Microsoft.EntityFrameworkCore;
using ReMarket.Domain.Abstractions;
using ReMarket.Domain.Entities;
using ReMarket.Domain.Enums;

namespace ReMarket.Infrastructure.Persistence;

public class EfUnitOfWork(ReMarketDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

public class EfCategoryRepository(ReMarketDbContext db) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default) =>
        await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Categories.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default)
    {
        var lower = name.Trim().ToLower();
        return db.Categories.AnyAsync(x => x.Name.ToLower() == lower, ct);
    }

    public void Add(Category category) => db.Categories.Add(category);
    public void Remove(Category category) => db.Categories.Remove(category);
}

public class EfListingRepository(ReMarketDbContext db) : IListingRepository
{
    public async Task<(IReadOnlyList<Listing> Items, int TotalCount)> SearchAsync(
        Guid? categoryId, string? search, decimal? maxPrice, ListingCondition? condition,
        int skip, int take, CancellationToken ct = default)
    {
        var query = db.Listings.AsNoTracking().Where(x => x.Status == ListingStatus.Active);
        if (categoryId.HasValue) query = query.Where(x => x.CategoryId == categoryId.Value);
        if (maxPrice.HasValue) query = query.Where(x => x.AskingPrice <= maxPrice.Value);
        if (condition.HasValue) query = query.Where(x => x.Condition == condition.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x => x.Title.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }

    public Task<Listing?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Listings.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Listing>> GetHiddenByReportsAsync(CancellationToken ct = default) =>
        await db.Listings.AsNoTracking()
            .Where(x => x.Status == ListingStatus.HiddenByReports)
            .OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public void Add(Listing listing) => db.Listings.Add(listing);
}

public class EfOfferRepository(ReMarketDbContext db) : IOfferRepository
{
    public Task<Offer?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Offers.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Offer>> GetByListingIdAsync(Guid listingId, CancellationToken ct = default) =>
        await db.Offers.Where(x => x.ListingId == listingId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Offer>> GetByBuyerIdAsync(Guid buyerId, CancellationToken ct = default) =>
        await db.Offers.AsNoTracking().Where(x => x.BuyerId == buyerId).OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public Task<Offer?> GetAcceptedByListingIdAsync(Guid listingId, CancellationToken ct = default) =>
        db.Offers.FirstOrDefaultAsync(x => x.ListingId == listingId && x.Status == OfferStatus.Accepted, ct);

    public void Add(Offer offer) => db.Offers.Add(offer);
}

public class EfListingReportRepository(ReMarketDbContext db) : IListingReportRepository
{
    public Task<bool> ExistsAsync(Guid listingId, Guid reporterId, CancellationToken ct = default) =>
        db.ListingReports.AnyAsync(x => x.ListingId == listingId && x.ReporterId == reporterId, ct);

    public async Task<IReadOnlyList<ListingReport>> GetByListingIdAsync(Guid listingId, CancellationToken ct = default) =>
        await db.ListingReports.AsNoTracking().Where(x => x.ListingId == listingId)
            .OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public void Add(ListingReport report) => db.ListingReports.Add(report);
}

public class EfTransactionRepository(ReMarketDbContext db) : ITransactionRepository
{
    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Transactions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> ExistsForListingAsync(Guid listingId, CancellationToken ct = default) =>
        db.Transactions.AnyAsync(x => x.ListingId == listingId, ct);

    public async Task<IReadOnlyList<Transaction>> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        await db.Transactions.AsNoTracking().Where(x => x.BuyerId == userId || x.SellerId == userId)
            .OrderByDescending(x => x.CompletedAt).ToListAsync(ct);

    public void Add(Transaction transaction) => db.Transactions.Add(transaction);
}

public class EfSellerReviewRepository(ReMarketDbContext db) : ISellerReviewRepository
{
    public Task<bool> ExistsForTransactionAsync(Guid transactionId, CancellationToken ct = default) =>
        db.SellerReviews.AnyAsync(x => x.TransactionId == transactionId, ct);

    public async Task<IReadOnlyList<SellerReview>> GetBySellerIdAsync(Guid sellerId, CancellationToken ct = default) =>
        await db.SellerReviews.AsNoTracking().Where(x => x.SellerId == sellerId)
            .OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public void Add(SellerReview review) => db.SellerReviews.Add(review);
}
