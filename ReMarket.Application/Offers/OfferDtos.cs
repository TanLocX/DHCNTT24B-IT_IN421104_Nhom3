using ReMarket.Domain.Entities;

namespace ReMarket.Application.Offers;

public record OfferDto(
    Guid Id,
    Guid ListingId,
    Guid BuyerId,
    decimal OfferedPrice,
    string Note,
    string Status,
    DateTime CreatedAt,
    DateTime? RespondedAt);

public static class OfferMappingExtensions
{
    public static OfferDto ToDto(this Offer o) =>
        new(o.Id, o.ListingId, o.BuyerId, o.OfferedPrice, o.Note, o.Status.ToString(), o.CreatedAt, o.RespondedAt);
}
