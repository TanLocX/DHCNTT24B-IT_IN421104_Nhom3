using ReMarket.Application.Common;
using ReMarket.Domain.Abstractions;
using ReMarket.Domain.Entities;
using ReMarket.Domain.Enums;

namespace ReMarket.Application.Transactions;

public class TransactionService(
    IListingRepository listings,
    IOfferRepository offers,
    ITransactionRepository transactions,
    IQrTokenService qrTokens,
    IUnitOfWork uow,
    TimeProvider clock)
{
    public async Task<DealQrDto> GenerateDealQrAsync(Guid listingId, Guid sellerId, CancellationToken ct = default)
    {
        var listing = await listings.GetByIdAsync(listingId, ct)
            ?? throw new NotFoundException("Listing not found.");

        if (listing.SellerId != sellerId)
            throw new ForbiddenException("Only the listing seller can generate a deal QR.");

        if (listing.Status == ListingStatus.Sold || await transactions.ExistsForListingAsync(listing.Id, ct))
            throw new ConflictException("This listing has already been sold.");

        if (listing.Status != ListingStatus.Reserved)
            throw new BusinessRuleException($"Deal QR can only be generated for a reserved listing. Current status: '{listing.Status}'.");

        var accepted = await offers.GetAcceptedByListingIdAsync(listing.Id, ct)
            ?? throw new BusinessRuleException("No accepted offer found for this listing.");

        var qr = qrTokens.Generate(listing.Id, accepted.Id, listing.SellerId, accepted.BuyerId, accepted.OfferedPrice);
        return new DealQrDto(listing.Id, accepted.Id, accepted.BuyerId, accepted.OfferedPrice, qr.Token, qr.ExpiresAtUtc);
    }

    public async Task<TransactionDto> ConfirmDealByQrAsync(string qrToken, Guid buyerId, CancellationToken ct = default)
    {
        var verified = qrTokens.Verify(qrToken);
        if (!verified.IsValid || verified.Payload is null)
            throw new BusinessRuleException(verified.Error ?? "Invalid or expired QR token.");

        var payload = verified.Payload;
        if (payload.BuyerId != buyerId)
            throw new ForbiddenException("Only the accepted buyer can confirm this deal.");

        var listing = await listings.GetByIdAsync(payload.ListingId, ct)
            ?? throw new NotFoundException("Listing not found.");

        if (listing.Status == ListingStatus.Sold || await transactions.ExistsForListingAsync(listing.Id, ct))
            throw new ConflictException("This deal has already been confirmed.");

        if (listing.Status != ListingStatus.Reserved)
            throw new BusinessRuleException($"Listing must be reserved to complete deal. Current status: '{listing.Status}'.");

        var accepted = await offers.GetAcceptedByListingIdAsync(listing.Id, ct);
        if (accepted is null || accepted.Id != payload.OfferId || accepted.BuyerId != buyerId)
            throw new BusinessRuleException("Accepted offer does not match QR payload.");

        var now = clock.GetUtcNow().UtcDateTime;
        listing.CompleteSale();
        var tx = Transaction.Complete(listing.Id, accepted.Id, listing.SellerId, accepted.BuyerId, accepted.OfferedPrice, now);
        transactions.Add(tx);
        await uow.SaveChangesAsync(ct);
        return tx.ToDto();
    }

    public async Task<IReadOnlyList<TransactionDto>> GetMyTransactionsAsync(Guid userId, CancellationToken ct = default)
    {
        var list = await transactions.GetByUserIdAsync(userId, ct);
        return list.Select(t => t.ToDto()).ToList();
    }
}
