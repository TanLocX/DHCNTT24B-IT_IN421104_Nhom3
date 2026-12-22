using ReMarket.Domain.Entities;

namespace ReMarket.Application.Transactions;

public record DealQrDto(
    Guid ListingId,
    Guid OfferId,
    Guid BuyerId,
    decimal FinalPrice,
    string QrToken,
    DateTime ExpiresAtUtc);

public record TransactionDto(
    Guid Id,
    Guid ListingId,
    Guid OfferId,
    Guid SellerId,
    Guid BuyerId,
    decimal FinalPrice,
    DateTime CompletedAt,
    bool QrVerified);

public static class TransactionMappingExtensions
{
    public static TransactionDto ToDto(this Transaction t) =>
        new(t.Id, t.ListingId, t.OfferId, t.SellerId, t.BuyerId, t.FinalPrice, t.CompletedAt, t.QrVerified);
}
