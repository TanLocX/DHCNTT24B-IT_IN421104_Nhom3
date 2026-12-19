using FluentAssertions;
using Moq;
using ReMarket.Application.Common;
using ReMarket.Application.Reviews;
using ReMarket.Domain.Abstractions;
using ReMarket.Domain.Entities;

namespace ReMarket.Tests.Reviews;

public class ReviewServiceTests
{
    private readonly Mock<ITransactionRepository> _transactions = new();
    private readonly Mock<ISellerReviewRepository> _reviews = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly ReviewService _service;

    public ReviewServiceTests()
    {
        _service = new ReviewService(_transactions.Object, _reviews.Object, _uow.Object);
    }

    private static Transaction CreateTx(Guid? sellerId = null, Guid? buyerId = null) =>
        Transaction.Complete(
            Guid.NewGuid(), Guid.NewGuid(),
            sellerId ?? Guid.NewGuid(), buyerId ?? Guid.NewGuid(),
            150_000m, new DateTime(2026, 12, 19, 8, 0, 0, DateTimeKind.Utc));

    [Fact]
    public async Task Create_WithValidBuyerAndRating_SavesAndReturnsDto()
    {
        var tx = CreateTx();
        _transactions.Setup(t => t.GetByIdAsync(tx.Id, default)).ReturnsAsync(tx);
        _reviews.Setup(r => r.ExistsForTransactionAsync(tx.Id, default)).ReturnsAsync(false);

        var dto = await _service.CreateAsync(new CreateReviewCommand(tx.Id, tx.BuyerId, 5, "Great seller!"));

        dto.TransactionId.Should().Be(tx.Id);
        dto.SellerId.Should().Be(tx.SellerId);
        dto.ReviewerId.Should().Be(tx.BuyerId);
        dto.Rating.Should().Be(5);
        _reviews.Verify(r => r.Add(It.IsAny<SellerReview>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Create_WhenTransactionNotFound_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _transactions.Setup(t => t.GetByIdAsync(id, default)).ReturnsAsync((Transaction?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.CreateAsync(new CreateReviewCommand(id, Guid.NewGuid(), 5, "")));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Create_WhenReviewerIsNotBuyer_ThrowsForbiddenException()
    {
        var tx = CreateTx();
        _transactions.Setup(t => t.GetByIdAsync(tx.Id, default)).ReturnsAsync(tx);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.CreateAsync(new CreateReviewCommand(tx.Id, Guid.NewGuid(), 5, "")));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Create_WhenAlreadyReviewed_ThrowsConflictException()
    {
        var tx = CreateTx();
        _transactions.Setup(t => t.GetByIdAsync(tx.Id, default)).ReturnsAsync(tx);
        _reviews.Setup(r => r.ExistsForTransactionAsync(tx.Id, default)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(new CreateReviewCommand(tx.Id, tx.BuyerId, 4, "Again")));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Create_WithOutOfRangeRating_ThrowsArgumentOutOfRangeException(int rating)
    {
        var tx = CreateTx();
        _transactions.Setup(t => t.GetByIdAsync(tx.Id, default)).ReturnsAsync(tx);
        _reviews.Setup(r => r.ExistsForTransactionAsync(tx.Id, default)).ReturnsAsync(false);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.CreateAsync(new CreateReviewCommand(tx.Id, tx.BuyerId, rating, "")));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task GetBySeller_WithMultipleReviews_CalculatesAverageRating()
    {
        var sellerId = Guid.NewGuid();
        var list = new[]
        {
            SellerReview.Create(Guid.NewGuid(), sellerId, Guid.NewGuid(), 5, "Fast"),
            SellerReview.Create(Guid.NewGuid(), sellerId, Guid.NewGuid(), 4, "Good"),
            SellerReview.Create(Guid.NewGuid(), sellerId, Guid.NewGuid(), 4, "Nice")
        };
        _reviews.Setup(r => r.GetBySellerIdAsync(sellerId, default)).ReturnsAsync(list);

        var summary = await _service.GetBySellerAsync(sellerId);

        summary.TotalReviews.Should().Be(3);
        summary.AverageRating.Should().Be(4.33);
        summary.Reviews.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetBySeller_WhenNoReviews_ReturnsZeroAverage()
    {
        var sellerId = Guid.NewGuid();
        _reviews.Setup(r => r.GetBySellerIdAsync(sellerId, default)).ReturnsAsync([]);

        var summary = await _service.GetBySellerAsync(sellerId);

        summary.TotalReviews.Should().Be(0);
        summary.AverageRating.Should().Be(0);
        summary.Reviews.Should().BeEmpty();
    }
}
