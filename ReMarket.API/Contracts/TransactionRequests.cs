using System.ComponentModel.DataAnnotations;

namespace ReMarket.API.Contracts;

public class ConfirmDealByQrRequest
{
    [Required]
    public string QrToken { get; init; } = "";
}
