using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text;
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
        var links = Helpers.GetProperty(body, "links");
        Assert.Equal(JsonValueKind.Array, links.ValueKind);


        var actualLinks = links.EnumerateArray()
            .Select(link => (
                Rel: Helpers.GetProperty(link, "rel").GetString(),
                Href: Helpers.GetProperty(link, "href").GetString(),
                Method: Helpers.GetProperty(link, "method").GetString()))
            .OrderBy(link => link.Rel, StringComparer.Ordinal);


        (string? Rel, string? Href, string? Method)[] expectedLinks =
        [
            ("cars", "/api/v1/cars", "GET"),
            ("logout", $"/api/v1/authentications/tokens/{tokenId}", "POST"),
            ("wishlist", "/api/v1/wishlists/cars", "GET")
        ];


        Assert.Equal(expectedLinks, actualLinks);
    }

    [Fact]
    public async Task Login_WithMalformedJson_ReturnsBadRequest()
    {
        using var client = ApiTestClient.Create();
        using var content = new StringContent("{", Encoding.UTF8, "application/json");

        using var response = await client.PostAsync("/api/v1/Authentications/tokens", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorizedAndUnauthenticatedReply()
    {
        using var client = ApiTestClient.Create();

        using var response = await Helpers.LoginAsync("user1", "invalid-password", client);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(Helpers.GetProperty(body, "authenticated").GetBoolean());
    }

    [Fact]
    public async Task Logout_WithoutToken_ReturnsUnauthorized()
    {
        using var client = ApiTestClient.Create();

        using var response = await client.PostAsync(
            "/api/v1/authentications/tokens/missing-token",
            new StringContent(string.Empty));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithMismatchedJwtId_ReturnsForbidden()
    {
        using var client = ApiTestClient.Create();
        await Helpers.AuthenticateAsAdminAsync(client);

        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        var tokenId = new JwtSecurityTokenHandler().ReadJwtToken(token).Id;

        using var response = await client.PostAsync(
            $"/api/v1/authentications/tokens/{tokenId}-mismatch",
            new StringContent(string.Empty));


        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithMatchingJwtId_ReturnsOk()
    {
        using var client = ApiTestClient.Create();
        await Helpers.AuthenticateAsAdminAsync(client);

        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        var tokenId = new JwtSecurityTokenHandler().ReadJwtToken(token).Id;

        using var response = await client.PostAsync(
            $"/api/v1/authentications/tokens/{tokenId}",
            new StringContent(string.Empty));


        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Logged out successfully.", Helpers.GetProperty(body, "message").GetString());
    }
}
