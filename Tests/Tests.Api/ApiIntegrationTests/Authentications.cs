using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;


namespace Tests.Api.ApiIntegrationTests;


public class Authentications
{
    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOk()
    {
        using var client = ApiTestClient.Create();


        using var response = await Helpers.LoginAsync("user1", "password1", client);


        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


        [Fact]
    public async Task Login_WithValidCredentials_ReturnsCorrectResponse()
    {
        using var client = ApiTestClient.Create();


        using var response = await Helpers.LoginAsync("user1", "password1", client);


        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("reply").GetProperty("authenticated").GetBoolean());
    }


    [Fact]
    public async Task Login_WithValidCredentials_ReturnsLinks()
    {
        using var client = ApiTestClient.Create();


        using var response = await Helpers.LoginAsync("user1", "password1", client);


        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = Helpers.GetProperty(body, "token").GetString();
        var tokenId = new JwtSecurityTokenHandler().ReadJwtToken(token).Id;


        var actualLinks = Helpers.GetProperty(body, "links").EnumerateArray()
            .Select(link => (
                Rel: Helpers.GetProperty(link, "rel").GetString(),
                Href: Helpers.GetProperty(link, "href").GetString(),
                Method: Helpers.GetProperty(link, "method").GetString()));


        (string? Rel, string? Href, string? Method)[] expectedLinks =
        [
            ("cars", "/api/v1/cars", "GET"),
            ("wishlist", "/api/v1/wishlist/cars", "GET"),
            ("logout", $"/api/v1/authentications/tokens/{tokenId}", "POST")
        ];


        Assert.Equal(expectedLinks, actualLinks);
    }
   
}
