namespace BachelorProduct.Contracts.Models;

public class PagedResponse<T>
{
    public List<T> Results { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public List<HateoasLink> Links { get; set; } = [];
}
