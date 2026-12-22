using ReMarket.Application.Common;
using ReMarket.Domain.Abstractions;
using ReMarket.Domain.Entities;
using ReMarket.Domain.Enums;

namespace ReMarket.Application.Offers;

public record CreateOfferCommand(Guid ListingId, Guid BuyerId, decimal OfferedPrice, string Note = "");

public class OfferService(
    IListingRepository listings,
    IOfferRepository offers,
    IUnitOfWork uow,
    TimeProvider clock)
{
    public async Task<OfferDto> CreateAsync(CreateOfferCommand cmd, CancellationToken ct = default)
    {
        var listing = await listings.GetByIdAsync(cmd.ListingId, ct)
            ?? throw new NotFoundException("Listing not found.");

        if (listing.SellerId == cmd.BuyerId)
            throw new BusinessRuleException("Seller cannot make an offer on their own listing.");

        if (listing.Status != ListingStatus.Active)
            throw new BusinessRuleException($"Cannot make an offer on a listing with status '{listing.Status}'.");

        var offer = Offer.Create(listing.Id, cmd.BuyerId, cmd.OfferedPrice, cmd.Note ?? "");
        offers.Add(offer);
        await uow.SaveChangesAsync(ct);
        return offer.ToDto();
    }

    public async Task<IReadOnlyList<OfferDto>> GetByListingAsync(
        Guid listingId, Guid requesterId, bool isAdmin = false, CancellationToken ct = default)
    {
        var listing = await listings.GetByIdAsync(listingId, ct)
            ?? throw new NotFoundException("Listing not found.");

        if (listing.SellerId != requesterId && !isAdmin)
            throw new ForbiddenException("Only the seller or admin can view offers for this listing.");

        var list = await offers.GetByListingIdAsync(listingId, ct);
        return list.Select(o => o.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<OfferDto>> GetByBuyerAsync(Guid buyerId, CancellationToken ct = default)
    {
        var list = await offers.GetByBuyerIdAsync(buyerId, ct);
        return list.Select(o => o.ToDto()).ToList();
    }

    public async Task<OfferDto> AcceptAsync(Guid offerId, Guid sellerId, CancellationToken ct = default)
    {
        var offer = await offers.GetByIdAsync(offerId, ct)
            ?? throw new NotFoundException("Offer not found.");

        var listing = await listings.GetByIdAsync(offer.ListingId, ct)
            ?? throw new NotFoundException("Listing not found.");

        if (listing.SellerId != sellerId)
            throw new ForbiddenException("Only the listing seller can accept an offer.");

        if (listing.Status != ListingStatus.Active)
            throw new BusinessRuleException($"Cannot accept an offer when listing status is '{listing.Status}'.");

        if (offer.Status != OfferStatus.Pending)
            throw new BusinessRuleException($"Cannot accept an offer with status '{offer.Status}'.");

        var now = clock.GetUtcNow().UtcDateTime;
        offer.Accept(now);

        var listingOffers = await offers.GetByListingIdAsync(listing.Id, ct);
        foreach (var other in listingOffers)
        {
            if (other.Id != offer.Id && other.Status == OfferStatus.Pending)
                other.Reject(now);
        }

        listing.Reserve();
        await uow.SaveChangesAsync(ct);
        return offer.ToDto();
    }

    public async Task<OfferDto> RejectAsync(Guid offerId, Guid sellerId, CancellationToken ct = default)
    {
        var offer = await offers.GetByIdAsync(offerId, ct)
            ?? throw new NotFoundException("Offer not found.");

        var listing = await listings.GetByIdAsync(offer.ListingId, ct)
            ?? throw new NotFoundException("Listing not found.");

        if (listing.SellerId != sellerId)
            throw new ForbiddenException("Only the listing seller can reject an offer.");

        if (offer.Status != OfferStatus.Pending)
            throw new BusinessRuleException($"Cannot reject an offer with status '{offer.Status}'.");

        offer.Reject(clock.GetUtcNow().UtcDateTime);
        await uow.SaveChangesAsync(ct);
        return offer.ToDto();
    }

    public async Task<OfferDto> WithdrawAsync(Guid offerId, Guid buyerId, CancellationToken ct = default)
    {
        var offer = await offers.GetByIdAsync(offerId, ct)
            ?? throw new NotFoundException("Offer not found.");

        if (offer.BuyerId != buyerId)
            throw new ForbiddenException("Only the buyer who created this offer can withdraw it.");

        if (offer.Status != OfferStatus.Pending)
            throw new BusinessRuleException($"Cannot withdraw an offer with status '{offer.Status}'.");

        offer.Withdraw(clock.GetUtcNow().UtcDateTime);
        await uow.SaveChangesAsync(ct);
        return offer.ToDto();
    }
}
