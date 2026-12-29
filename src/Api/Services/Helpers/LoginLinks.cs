using System.IdentityModel.Tokens.Jwt;
using BachelorProduct.Contracts.Dtos;

namespace BachelorProduct.Api.Services.Helpers;

public static class LoginLinks
{
    public static List<HateoasLink> Create(string token)
    {
        var tokenId = new JwtSecurityTokenHandler().ReadJwtToken(token).Id;

        return
        [
            new() { Rel = "cars", Href = "/api/v1/cars", Method = "GET" },
            new() { Rel = "wishlist", Href = "/api/v1/wishlists/cars", Method = "GET" },
            new() { Rel = "logout", Href = $"/api/v1/authentications/tokens/{tokenId}", Method = "POST" }
        ];
    }
}
