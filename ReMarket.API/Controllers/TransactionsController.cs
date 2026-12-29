using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ReMarket.API.Contracts;
using ReMarket.Application.Transactions;

namespace ReMarket.API.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class TransactionsController(TransactionService transactions) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out var id)
            ? id
            : throw new UnauthorizedAccessException("Missing or invalid user identifier claim.");

    [HttpPost("listings/{listingId:guid}/qr")]
    public async Task<ActionResult<DealQrDto>> GenerateDealQr(Guid listingId, CancellationToken ct) =>
        Ok(await transactions.GenerateDealQrAsync(listingId, CurrentUserId, ct));

    [HttpPost("transactions/confirm-qr")]
    [EnableRateLimiting("qr-confirm")]
    public async Task<ActionResult<TransactionDto>> ConfirmDealByQr(
        [FromBody] ConfirmDealByQrRequest req, CancellationToken ct) =>
        Ok(await transactions.ConfirmDealByQrAsync(req.QrToken, CurrentUserId, ct));

    [HttpGet("transactions/my")]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> GetMyTransactions(CancellationToken ct) =>
        Ok(await transactions.GetMyTransactionsAsync(CurrentUserId, ct));
}
