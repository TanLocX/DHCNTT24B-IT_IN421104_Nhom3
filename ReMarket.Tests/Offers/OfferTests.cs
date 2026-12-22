using FluentAssertions;
using Moq;
using ReMarket.Application.Common;
using ReMarket.Application.Offers;
using ReMarket.Domain.Abstractions;
using ReMarket.Domain.Entities;
using ReMarket.Domain.Enums;

namespace ReMarket.Tests.Offers;

public class OfferTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 8, 0, 0, TimeSpan.Zero);
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now; }

    private readonly Mock<IListingRepository> _listings = new();
    private readonly Mock<IOfferRepository> _offers = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly OfferService _service;

    public OfferTests() => _service = new OfferService(_listings.Object, _offers.Object, _uow.Object, new FixedClock(Now));

    private static Listing CreateListing(Guid? sellerId = null) =>
        Listing.Create(sellerId ?? Guid.NewGuid(), Guid.NewGuid(), "Book", "Good", 150_000m, ListingCondition.LikeNew, "Gate A");

    [Fact]
    public void Create_WithValidPrice_SetsPendingAndTrimsNote()
    {
        var offer = Offer.Create(Guid.NewGuid(), Guid.NewGuid(), 120_000m, "  Pickup today  ");
        offer.Status.Should().Be(OfferStatus.Pending);
        offer.OfferedPrice.Should().Be(120_000m);
        offer.Note.Should().Be("Pickup today");
        offer.RespondedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5000)]
    public void Create_WithNonPositivePrice_ThrowsArgumentOutOfRangeException(decimal price) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Offer.Create(Guid.NewGuid(), Guid.NewGuid(), price));

    [Fact]
    public void Accept_Reject_Withdraw_FromPending_UpdatesStatusAndRespondedAt()
    {
        var now = Now.UtcDateTime;
        var o1 = Offer.Create(Guid.NewGuid(), Guid.NewGuid(), 100_000m);
        var o2 = Offer.Create(Guid.NewGuid(), Guid.NewGuid(), 100_000m);
        var o3 = Offer.Create(Guid.NewGuid(), Guid.NewGuid(), 100_000m);

        o1.Accept(now);
        o2.Reject(now);
        o3.Withdraw(now);

        o1.Status.Should().Be(OfferStatus.Accepted);
        o2.Status.Should().Be(OfferStatus.Rejected);
        o3.Status.Should().Be(OfferStatus.Withdrawn);
        new[] { o1.RespondedAt, o2.RespondedAt, o3.RespondedAt }.Should().AllBeEquivalentTo(now);
    }

    [Fact]
    public void Transition_WhenNoLongerPending_ThrowsInvalidOperationException()
    {
        var now = Now.UtcDateTime;
        var offer = Offer.Create(Guid.NewGuid(), Guid.NewGuid(), 100_000m);
        offer.Accept(now);

        Assert.Throws<InvalidOperationException>(() => offer.Reject(now));
        Assert.Throws<InvalidOperationException>(() => offer.Withdraw(now));
        Assert.Throws<InvalidOperationException>(() => offer.Accept(now));
    }

    [Fact]
    public async Task CreateAsync_ValidBuyerAndActiveListing_SavesAndReturnsDto()
    {
        var listing = CreateListing();
        var buyerId = Guid.NewGuid();
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        var dto = await _service.CreateAsync(new CreateOfferCommand(listing.Id, buyerId, 130_000m, "Cash"));

        dto.ListingId.Should().Be(listing.Id);
        dto.BuyerId.Should().Be(buyerId);
        dto.Status.Should().Be(nameof(OfferStatus.Pending));
        _offers.Verify(o => o.Add(It.IsAny<Offer>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenListingNotFound_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _listings.Setup(l => l.GetByIdAsync(id, default)).ReturnsAsync((Listing?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.CreateAsync(new CreateOfferCommand(id, Guid.NewGuid(), 100_000m)));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenBuyerIsSeller_ThrowsBusinessRuleException()
    {
        var listing = CreateListing();
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.CreateAsync(new CreateOfferCommand(listing.Id, listing.SellerId, 100_000m)));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenListingNotActive_ThrowsBusinessRuleException()
    {
        var listing = CreateListing();
        listing.Reserve();
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.CreateAsync(new CreateOfferCommand(listing.Id, Guid.NewGuid(), 100_000m)));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task GetByListingAsync_WhenNotSellerAndNotAdmin_ThrowsForbiddenException()
    {
        var listing = CreateListing();
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.GetByListingAsync(listing.Id, Guid.NewGuid(), isAdmin: false));
    }

    [Fact]
    public async Task RejectAsync_BySeller_RejectsPendingOffer()
    {
        var listing = CreateListing();
        var offer = Offer.Create(listing.Id, Guid.NewGuid(), 120_000m);
        _offers.Setup(o => o.GetByIdAsync(offer.Id, default)).ReturnsAsync(offer);
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        var dto = await _service.RejectAsync(offer.Id, listing.SellerId);

        dto.Status.Should().Be(nameof(OfferStatus.Rejected));
        dto.RespondedAt.Should().Be(Now.UtcDateTime);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task RejectAsync_ByNonSeller_ThrowsForbiddenException()
    {
        var listing = CreateListing();
        var offer = Offer.Create(listing.Id, Guid.NewGuid(), 120_000m);
        _offers.Setup(o => o.GetByIdAsync(offer.Id, default)).ReturnsAsync(offer);
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.RejectAsync(offer.Id, Guid.NewGuid()));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task WithdrawAsync_ByBuyer_WithdrawsPendingOffer()
    {
        var buyerId = Guid.NewGuid();
        var offer = Offer.Create(Guid.NewGuid(), buyerId, 120_000m);
        _offers.Setup(o => o.GetByIdAsync(offer.Id, default)).ReturnsAsync(offer);

        var dto = await _service.WithdrawAsync(offer.Id, buyerId);

        dto.Status.Should().Be(nameof(OfferStatus.Withdrawn));
        dto.RespondedAt.Should().Be(Now.UtcDateTime);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task WithdrawAsync_ByOtherUser_ThrowsForbiddenException()
    {
        var offer = Offer.Create(Guid.NewGuid(), Guid.NewGuid(), 120_000m);
        _offers.Setup(o => o.GetByIdAsync(offer.Id, default)).ReturnsAsync(offer);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.WithdrawAsync(offer.Id, Guid.NewGuid()));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }
}
