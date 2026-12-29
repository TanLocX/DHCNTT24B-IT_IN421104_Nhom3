using System.ComponentModel.DataAnnotations;

namespace ReMarket.API.Contracts;

public class CreateOfferRequest
{
    [Range(typeof(decimal), "0.01", "999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal OfferedPrice { get; init; }

    [StringLength(500)]
    public string Note { get; init; } = "";
}
