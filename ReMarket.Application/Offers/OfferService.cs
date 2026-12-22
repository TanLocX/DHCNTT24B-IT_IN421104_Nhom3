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
}
