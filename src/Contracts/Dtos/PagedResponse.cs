namespace BachelorProduct.Contracts.Dtos;

public class PagedResponse<T>
{
    public List<T> Results { get; set; } = [];
    public int Limit { get; set; }
    public int Offset { get; set; }
    public int TotalCount { get; set; }
    public int Page => Offset / Limit + 1;
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)Limit);
    public List<HateoasLink> Links { get; set; } = [];
}
