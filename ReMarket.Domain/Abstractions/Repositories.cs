using ReMarket.Domain.Entities;
using ReMarket.Domain.Enums;

namespace ReMarket.Domain.Abstractions;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default);
    Task<Category?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default);
    void Add(Category category);
    void Remove(Category category);
}

public interface IListingRepository
{
    Task<(IReadOnlyList<Listing> Items, int TotalCount)> SearchAsync(
        Guid? categoryId, string? search, decimal? maxPrice, ListingCondition? condition,
        int skip, int take, CancellationToken ct = default);
    Task<Listing?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Listing>> GetHiddenByReportsAsync(CancellationToken ct = default);
    void Add(Listing listing);
}

public interface IOfferRepository
{
    Task<Offer?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Offer>> GetByListingIdAsync(Guid listingId, CancellationToken ct = default);
    Task<IReadOnlyList<Offer>> GetByBuyerIdAsync(Guid buyerId, CancellationToken ct = default);
    Task<Offer?> GetAcceptedByListingIdAsync(Guid listingId, CancellationToken ct = default);
    void Add(Offer offer);
}

public interface IListingReportRepository
{
    Task<bool> ExistsAsync(Guid listingId, Guid reporterId, CancellationToken ct = default);
    Task<IReadOnlyList<ListingReport>> GetByListingIdAsync(Guid listingId, CancellationToken ct = default);
    void Add(ListingReport report);
}

public interface ITransactionRepository
{
    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsForListingAsync(Guid listingId, CancellationToken ct = default);
    Task<IReadOnlyList<Transaction>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    void Add(Transaction transaction);
}

public interface ISellerReviewRepository
{
    Task<bool> ExistsForTransactionAsync(Guid transactionId, CancellationToken ct = default);
    Task<IReadOnlyList<SellerReview>> GetBySellerIdAsync(Guid sellerId, CancellationToken ct = default);
    void Add(SellerReview review);
}
