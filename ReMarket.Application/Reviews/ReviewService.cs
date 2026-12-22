using ReMarket.Application.Common;
using ReMarket.Domain.Abstractions;
using ReMarket.Domain.Entities;

namespace ReMarket.Application.Reviews;

public record CreateReviewCommand(Guid TransactionId, Guid ReviewerId, int Rating, string Comment);

public class ReviewService(
    ITransactionRepository transactions,
    ISellerReviewRepository reviews,
    IUnitOfWork uow)
{
    public async Task<SellerReviewDto> CreateAsync(CreateReviewCommand cmd, CancellationToken ct = default)
    {
        var tx = await transactions.GetByIdAsync(cmd.TransactionId, ct)
            ?? throw new NotFoundException("Transaction not found.");

        if (tx.BuyerId != cmd.ReviewerId)
            throw new ForbiddenException("Only the buyer of this transaction can leave a review.");

        if (await reviews.ExistsForTransactionAsync(tx.Id, ct))
            throw new ConflictException("This transaction has already been reviewed.");

        var review = SellerReview.Create(tx.Id, tx.SellerId, cmd.ReviewerId, cmd.Rating, cmd.Comment);
        reviews.Add(review);
        await uow.SaveChangesAsync(ct);
        return review.ToDto();
    }

    public async Task<SellerRatingSummaryDto> GetBySellerAsync(Guid sellerId, CancellationToken ct = default)
    {
        var list = await reviews.GetBySellerIdAsync(sellerId, ct);
        var avg = list.Count == 0 ? 0 : Math.Round(list.Average(r => r.Rating), 2);
        return new SellerRatingSummaryDto(sellerId, avg, list.Count, list.Select(r => r.ToDto()).ToList());
    }
}
