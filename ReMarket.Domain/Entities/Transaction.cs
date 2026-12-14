namespace ReMarket.Domain.Entities;

public class Transaction
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ListingId { get; private set; }
    public Guid OfferId { get; private set; }
    public Guid SellerId { get; private set; }
    public Guid BuyerId { get; private set; }
    public decimal FinalPrice { get; private set; }
    public DateTime CompletedAt { get; private set; }
    public bool QrVerified { get; private set; }

    private Transaction() { }

    public static Transaction Complete(Guid listingId, Guid offerId, Guid sellerId, Guid buyerId, decimal finalPrice, DateTime utcNow)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(finalPrice);
        return new()
        {
            ListingId = listingId, OfferId = offerId, SellerId = sellerId,
            BuyerId = buyerId, FinalPrice = finalPrice, CompletedAt = utcNow, QrVerified = true
        };
    }
}
