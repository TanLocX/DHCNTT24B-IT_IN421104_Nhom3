using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReMarket.API.Contracts;
using ReMarket.Application.Offers;
using ReMarket.Domain.Entities;

namespace ReMarket.API.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class OffersController(OfferService offers) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out var id)
            ? id
            : throw new UnauthorizedAccessException("Missing or invalid user identifier claim.");

    private bool IsAdmin => User.IsInRole(Roles.Admin);

    [HttpPost("listings/{listingId:guid}/offers")]
    public async Task<ActionResult<OfferDto>> Create(
        Guid listingId, [FromBody] CreateOfferRequest req, CancellationToken ct)
    {
        var dto = await offers.CreateAsync(new CreateOfferCommand(listingId, CurrentUserId, req.OfferedPrice, req.Note), ct);
        return Created($"/api/listings/{listingId}/offers", dto);
    }

    [HttpGet("listings/{listingId:guid}/offers")]
    public async Task<ActionResult<IReadOnlyList<OfferDto>>> GetByListing(Guid listingId, CancellationToken ct) =>
        Ok(await offers.GetByListingAsync(listingId, CurrentUserId, IsAdmin, ct));

    [HttpGet("offers/my")]
    public async Task<ActionResult<IReadOnlyList<OfferDto>>> GetMyOffers(CancellationToken ct) =>
        Ok(await offers.GetByBuyerAsync(CurrentUserId, ct));

    [HttpPost("offers/{offerId:guid}/accept")]
    public async Task<ActionResult<OfferDto>> Accept(Guid offerId, CancellationToken ct) =>
        Ok(await offers.AcceptAsync(offerId, CurrentUserId, ct));

    [HttpPost("offers/{offerId:guid}/reject")]
    public async Task<ActionResult<OfferDto>> Reject(Guid offerId, CancellationToken ct) =>
        Ok(await offers.RejectAsync(offerId, CurrentUserId, ct));

    [HttpPost("offers/{offerId:guid}/withdraw")]
    public async Task<ActionResult<OfferDto>> Withdraw(Guid offerId, CancellationToken ct) =>
        Ok(await offers.WithdrawAsync(offerId, CurrentUserId, ct));
}
