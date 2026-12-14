namespace ReMarket.Domain.Entities;

public class SellerReview
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TransactionId { get; private set; }
    public Guid SellerId { get; private set; }
    public Guid ReviewerId { get; private set; }
    public int Rating { get; private set; }
    public string Comment { get; private set; } = "";
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private SellerReview() { }

    public static SellerReview Create(Guid transactionId, Guid sellerId, Guid reviewerId, int rating, string comment = "")
    {
        if (rating is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5.");
        return new()
        {
            TransactionId = transactionId, SellerId = sellerId,
            ReviewerId = reviewerId, Rating = rating, Comment = comment.Trim()
        };
    }
}
