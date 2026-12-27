using System.ComponentModel.DataAnnotations;

namespace BachelorProduct.Contracts.Dtos;

public class PaginationQuery
{
    [Range(1, 100)]
    public int Limit { get; set; } = 10;

    [Range(0, 1_000_000)]
    public int Offset { get; set; } = 0;
}
