using FluentAssertions;
using Moq;
using ReMarket.Application.Common;
using ReMarket.Application.Offers;
using ReMarket.Domain.Abstractions;
using ReMarket.Domain.Entities;
using ReMarket.Domain.Enums;

namespace ReMarket.Tests.Offers;

public class AcceptOfferCommandTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero);
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now; }

    private readonly Mock<IListingRepository> _listings = new();
    private readonly Mock<IOfferRepository> _offers = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly OfferService _service;

    public AcceptOfferCommandTests() =>
        _service = new OfferService(_listings.Object, _offers.Object, _uow.Object, new FixedClock(Now));

    private static Listing CreateListing() =>
        Listing.Create(Guid.NewGuid(), Guid.NewGuid(), "Casio", "Good", 400_000m, ListingCondition.Good, "Library");

    [Fact]
    public async Task AcceptAsync_ValidPendingOffer_AcceptsAutoRejectsOtherPendingAndReservesListing()
    {
        var listing = CreateListing();
        var target = Offer.Create(listing.Id, Guid.NewGuid(), 380_000m);
        var other1 = Offer.Create(listing.Id, Guid.NewGuid(), 350_000m);
        var other2 = Offer.Create(listing.Id, Guid.NewGuid(), 360_000m);
        var withdrawn = Offer.Create(listing.Id, Guid.NewGuid(), 340_000m);
        var withdrawnAt = Now.AddHours(-1).UtcDateTime;
        withdrawn.Withdraw(withdrawnAt);

        _offers.Setup(o => o.GetByIdAsync(target.Id, default)).ReturnsAsync(target);
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);
        _offers.Setup(o => o.GetByListingIdAsync(listing.Id, default))
            .ReturnsAsync([target, other1, other2, withdrawn]);

        var dto = await _service.AcceptAsync(target.Id, listing.SellerId);

        dto.Id.Should().Be(target.Id);
        dto.Status.Should().Be(nameof(OfferStatus.Accepted));
        target.Status.Should().Be(OfferStatus.Accepted);
        target.RespondedAt.Should().Be(Now.UtcDateTime);
        other1.Status.Should().Be(OfferStatus.Rejected);
        other1.RespondedAt.Should().Be(Now.UtcDateTime);
        other2.Status.Should().Be(OfferStatus.Rejected);
        other2.RespondedAt.Should().Be(Now.UtcDateTime);
        withdrawn.Status.Should().Be(OfferStatus.Withdrawn);
        withdrawn.RespondedAt.Should().Be(withdrawnAt);
        listing.Status.Should().Be(ListingStatus.Reserved);
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task AcceptAsync_WhenOfferNotFound_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _offers.Setup(o => o.GetByIdAsync(id, default)).ReturnsAsync((Offer?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.AcceptAsync(id, Guid.NewGuid()));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task AcceptAsync_WhenCallerIsNotSeller_ThrowsForbiddenException()
    {
        var listing = CreateListing();
        var offer = Offer.Create(listing.Id, Guid.NewGuid(), 380_000m);
        _offers.Setup(o => o.GetByIdAsync(offer.Id, default)).ReturnsAsync(offer);
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.AcceptAsync(offer.Id, Guid.NewGuid()));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task AcceptAsync_WhenListingNotActive_ThrowsBusinessRuleException()
    {
        var listing = CreateListing();
        listing.Reserve();
        var offer = Offer.Create(listing.Id, Guid.NewGuid(), 380_000m);
        _offers.Setup(o => o.GetByIdAsync(offer.Id, default)).ReturnsAsync(offer);
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AcceptAsync(offer.Id, listing.SellerId));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task AcceptAsync_WhenOfferNotPending_ThrowsBusinessRuleException()
    {
        var listing = CreateListing();
        var offer = Offer.Create(listing.Id, Guid.NewGuid(), 380_000m);
        offer.Reject(Now.AddMinutes(-10).UtcDateTime);
        _offers.Setup(o => o.GetByIdAsync(offer.Id, default)).ReturnsAsync(offer);
        _listings.Setup(l => l.GetByIdAsync(listing.Id, default)).ReturnsAsync(listing);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AcceptAsync(offer.Id, listing.SellerId));
        _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }
}
