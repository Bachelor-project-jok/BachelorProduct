using BachelorProduct.Contracts.Dtos;

namespace BachelorProduct.Api.Services.Helpers;

public static class PaginationLinks
{
    public static List<HateoasLink> Create(string path, int page, int pageSize, int totalPages)
    {
        HateoasLink PageLink(string rel, int pageNumber) => new()
        {
            Rel = rel,
            Href = $"{path}?page={pageNumber}&pageSize={pageSize}",
            Method = "GET"
        };

        var links = new List<HateoasLink> { PageLink("self", page) };

        if (totalPages > 0)
        {
            links.Add(PageLink("first", 1));

            if (page > 1)
            {
                links.Add(PageLink("prev", Math.Min(page - 1, totalPages)));
            }

            if (page < totalPages)
            {
                links.Add(PageLink("next", page + 1));
            }

            links.Add(PageLink("last", totalPages));
        }

        return links;
    }
}
