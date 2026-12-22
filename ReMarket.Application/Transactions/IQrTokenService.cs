namespace ReMarket.Application.Transactions;

public record QrDealPayload(
    Guid ListingId,
    Guid OfferId,
    Guid SellerId,
    Guid BuyerId,
    decimal FinalPrice,
    DateTime ExpiresAtUtc);

public record QrTokenResult(string Token, DateTime ExpiresAtUtc);

public record QrVerifyResult(bool IsValid, QrDealPayload? Payload = null, string? Error = null);

public interface IQrTokenService
{
    QrTokenResult Generate(Guid listingId, Guid offerId, Guid sellerId, Guid buyerId, decimal finalPrice);
    QrVerifyResult Verify(string token);
}
