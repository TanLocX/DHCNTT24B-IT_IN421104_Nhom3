using System.ComponentModel.DataAnnotations;

namespace ReMarket.API.Contracts;

public class CreateReviewRequest
{
    [Range(1, 5)]
    public int Rating { get; init; }

    [StringLength(500)]
    public string Comment { get; init; } = "";
}
