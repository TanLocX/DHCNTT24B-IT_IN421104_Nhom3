using ReMarket.Domain.Enums;

namespace ReMarket.Domain.Entities;

public class Offer
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ListingId { get; private set; }
    public Guid BuyerId { get; private set; }
    public decimal OfferedPrice { get; private set; }
    public string Note { get; private set; } = "";
    public OfferStatus Status { get; private set; } = OfferStatus.Pending;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; private set; }

    private Offer() { }

    public static Offer Create(Guid listingId, Guid buyerId, decimal offeredPrice, string note = "")
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(offeredPrice);
        return new() { ListingId = listingId, BuyerId = buyerId, OfferedPrice = offeredPrice, Note = note.Trim() };
    }

    public void Accept(DateTime utcNow) => TransitionTo(OfferStatus.Accepted, utcNow);
    public void Reject(DateTime utcNow) => TransitionTo(OfferStatus.Rejected, utcNow);
    public void Withdraw(DateTime utcNow) => TransitionTo(OfferStatus.Withdrawn, utcNow);

    private void TransitionTo(OfferStatus next, DateTime utcNow)
    {
        if (Status != OfferStatus.Pending) throw new InvalidOperationException("Offer is no longer pending.");
        Status = next;
        RespondedAt = utcNow;
    }
}
