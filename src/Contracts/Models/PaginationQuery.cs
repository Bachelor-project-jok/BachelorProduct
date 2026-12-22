using System.ComponentModel.DataAnnotations;

namespace BachelorProduct.Contracts.Models;

public class PaginationQuery
{
    [Range(1, 1_000_000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}
