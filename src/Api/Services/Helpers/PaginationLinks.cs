using BachelorProduct.Contracts.Dtos;

namespace BachelorProduct.Api.Services.Helpers;

public static class PaginationLinks
{
    public static List<HateoasLink> Create(string path, int limit, int offset, int totalCount)
    {
        HateoasLink PageLink(string rel, int linkOffset) => new()
        {
            Rel = rel,
            Href = $"{path}?limit={limit}&offset={linkOffset}",
            Method = "GET"
        };

        var links = new List<HateoasLink> { PageLink("self", offset) };

        if (totalCount > 0)
        {
            var lastOffset = (totalCount - 1) / limit * limit;

            links.Add(PageLink("first", 0));

            if (offset > 0)
            {
                links.Add(PageLink("prev", Math.Clamp(offset - limit, 0, lastOffset)));
            }

            if (offset + limit < totalCount)
            {
                links.Add(PageLink("next", offset + limit));
            }

            links.Add(PageLink("last", lastOffset));
        }

        return links;
    }
}
