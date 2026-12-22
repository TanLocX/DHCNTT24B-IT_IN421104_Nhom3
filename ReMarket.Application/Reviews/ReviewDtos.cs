using ReMarket.Domain.Entities;

namespace ReMarket.Application.Reviews;

public record SellerReviewDto(
    Guid Id,
    Guid TransactionId,
    Guid SellerId,
    Guid ReviewerId,
    int Rating,
    string Comment,
    DateTime CreatedAt);

public record SellerRatingSummaryDto(
    Guid SellerId,
    double AverageRating,
    int TotalReviews,
    IReadOnlyList<SellerReviewDto> Reviews);

public static class ReviewMappingExtensions
{
    public static SellerReviewDto ToDto(this SellerReview r) =>
        new(r.Id, r.TransactionId, r.SellerId, r.ReviewerId, r.Rating, r.Comment, r.CreatedAt);
}
