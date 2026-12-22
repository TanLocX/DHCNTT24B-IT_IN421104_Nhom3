using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReMarket.API.Contracts;
using ReMarket.Application.Reviews;

namespace ReMarket.API.Controllers;

[ApiController]
[Route("api")]
public class ReviewsController(ReviewService reviews) : ControllerBase
{
    [HttpPost("transactions/{transactionId:guid}/reviews")]
    [Authorize]
    public async Task<ActionResult<SellerReviewDto>> Create(
        Guid transactionId, [FromBody] CreateReviewRequest req, CancellationToken ct)
    {
        var reviewerId = Guid.Parse(User.FindFirst("sub")!.Value);
        var dto = await reviews.CreateAsync(new CreateReviewCommand(transactionId, reviewerId, req.Rating, req.Comment), ct);
        return Created($"/api/sellers/{dto.SellerId}/reviews", dto);
    }

    [HttpGet("sellers/{sellerId:guid}/reviews")]
    [AllowAnonymous]
    public async Task<ActionResult<SellerRatingSummaryDto>> GetBySeller(Guid sellerId, CancellationToken ct) =>
        Ok(await reviews.GetBySellerAsync(sellerId, ct));
}
