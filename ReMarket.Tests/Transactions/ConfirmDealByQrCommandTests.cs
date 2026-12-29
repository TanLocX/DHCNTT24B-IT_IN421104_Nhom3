using FluentAssertions;
using Moq;
using ReMarket.Application.Common;
using ReMarket.Application.Transactions;
using ReMarket.Domain.Abstractions;
using ReMarket.Domain.Entities;
using ReMarket.Domain.Enums;
using ReMarket.Tests.Support;

namespace ReMarket.Tests.Transactions;

public class ConfirmDealByQrCommandTests
{
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));
    private readonly Mock<IListingRepository> _listings = new();
    private readonly Mock<IOfferRepository> _offers = new();
    private readonly Mock<ITransactionRepository> _transactions = new();
    private readonly Mock<IQrTokenService> _qr = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly TransactionService _service;

    public ConfirmDealByQrCommandTests() =>
        _service = new TransactionService(
            _listings.Object, _offers.Object, _transactions.Object, _qr.Object, _uow.Object, _clock);

    private (Listing listing, Offer offer, QrDealPayload payload) SeedReservedDeal()
    {
        var listing = Listing.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Casio FX-580VN X", "Good", 400_000m, ListingCondition.Good, "Library");
        listing.Reserve();
        var offer = Offer.Create(listing.Id, Guid.NewGuid(), 380_000m);
        offer.Accept(_clock.GetUtcNow().UtcDateTime);
        var payload = new QrDealPayload(
            listing.Id, offer.Id, listing.SellerId, offer.BuyerId, offer.OfferedPrice,
            _clock.GetUtcNow().UtcDateTime.AddMinutes(15));
        return (listing, offer, payload);
    }

    [Fact]
    public async Task GenerateDealQrAsync_BySellerOnReservedListing_ReturnsSignedQr()
    {
        var (listing, offer, payload) = SeedReservedDeal();
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);
        _offers.Setup(o => o.GetAcceptedByListingIdAsync(listing.Id, default)).ReturnsAsync(offer);
        _qr.Setup(q => q.Generate(listing.Id, offer.Id, listing.SellerId, offer.BuyerId, offer.OfferedPrice))
            .Returns(new QrTokenResult("signed.qr", payload.ExpiresAtUtc));

        var dto = await _service.GenerateDealQrAsync(listing.Id, listing.SellerId);

        dto.QrToken.Should().Be("signed.qr");
        dto.BuyerId.Should().Be(offer.BuyerId);
        dto.FinalPrice.Should().Be(380_000m);
    }

    [Fact]
    public async Task GenerateDealQrAsync_ByNonSeller_ThrowsForbiddenException()
    {
        var (listing, _, _) = SeedReservedDeal();
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.GenerateDealQrAsync(listing.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task GenerateDealQrAsync_WhenListingNotReserved_ThrowsBusinessRuleException()
    {
        var listing = Listing.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Book", "Good", 150_000m, ListingCondition.LikeNew, "Gate A");
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.GenerateDealQrAsync(listing.Id, listing.SellerId));
    }

    [Fact]
    public async Task ConfirmDealByQrAsync_ValidQrAndMatchingBuyer_CreatesTransactionAndMarksSold()
    {
        var (listing, offer, payload) = SeedReservedDeal();
        Transaction? saved = null;
        _qr.Setup(q => q.Verify("valid.qr")).Returns(new QrVerifyResult(true, payload));
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);
        _transactions.Setup(t => t.ExistsForListingAsync(listing.Id, default)).ReturnsAsync(false);
        _offers.Setup(o => o.GetAcceptedByListingIdAsync(listing.Id, default)).ReturnsAsync(offer);
        _transactions.Setup(t => t.Add(It.IsAny<Transaction>())).Callback<Transaction>(t => saved = t);

        var dto = await _service.ConfirmDealByQrAsync("valid.qr", offer.BuyerId);

        listing.Status.Should().Be(ListingStatus.Sold);
        saved.Should().NotBeNull();
        dto.QrVerified.Should().BeTrue();
        dto.FinalPrice.Should().Be(380_000m);
        dto.CompletedAt.Should().Be(_clock.GetUtcNow().UtcDateTime);
        _transactions.Verify(t => t.Add(It.IsAny<Transaction>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task ConfirmDealByQrAsync_WhenWrongBuyer_ThrowsForbiddenException()
    {
        var (_, _, payload) = SeedReservedDeal();
        _qr.Setup(q => q.Verify("valid.qr")).Returns(new QrVerifyResult(true, payload));

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.ConfirmDealByQrAsync("valid.qr", Guid.NewGuid()));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task ConfirmDealByQrAsync_WhenAlreadyConfirmed_ThrowsConflictException()
    {
        var (listing, offer, payload) = SeedReservedDeal();
        _qr.Setup(q => q.Verify("valid.qr")).Returns(new QrVerifyResult(true, payload));
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);
        _transactions.Setup(t => t.ExistsForListingAsync(listing.Id, default)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.ConfirmDealByQrAsync("valid.qr", offer.BuyerId));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task ConfirmDealByQrAsync_WhenListingAlreadySold_ThrowsConflictException()
    {
        var (listing, offer, payload) = SeedReservedDeal();
        listing.CompleteSale();
        _qr.Setup(q => q.Verify("valid.qr")).Returns(new QrVerifyResult(true, payload));
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<ConflictException>(() => _service.ConfirmDealByQrAsync("valid.qr", offer.BuyerId));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task ConfirmDealByQrAsync_WhenQrTamperedOrExpired_ThrowsBusinessRuleException()
    {
        _qr.Setup(q => q.Verify("bad.qr")).Returns(new QrVerifyResult(false, Error: "QR token has expired."));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ConfirmDealByQrAsync("bad.qr", Guid.NewGuid()));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task ConfirmDealByQrAsync_WhenListingNotFound_ThrowsNotFoundException()
    {
        var (_, offer, payload) = SeedReservedDeal();
        _qr.Setup(q => q.Verify("valid.qr")).Returns(new QrVerifyResult(true, payload));
        _listings.Setup(l => l.GetByIdAsync(payload.ListingId, default)).ReturnsAsync((Listing?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.ConfirmDealByQrAsync("valid.qr", offer.BuyerId));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }
}
