using System.Net;
using System.Net.Http.Json;
using System.Text.Json;


namespace Tests.Api.ApiIntegrationTests;


public class Wishlists
{
    private const string WishlistEndpoint = "/api/v1/wishlists/cars";


    [Fact]
    public async Task GetCarsFromWishlist_AsUnauthenticated_Returns401()
    {
        using var client = ApiTestClient.Create();


        using var response = await client.GetAsync(WishlistEndpoint);


        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    [Fact]
    public async Task GetCarsFromWishlist_AsAuthenticated_ReturnsPagedCarsWithLinks()
    {
        using var client = ApiTestClient.Create();
        await Helpers.AuthenticateAsUserAsync(client);


        using var addResponse = await client.PostAsync($"{WishlistEndpoint}/1", new StringContent(string.Empty));
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);


        using var response = await client.GetAsync($"{WishlistEndpoint}?limit=10&offset=0");


        Assert.Equal(HttpStatusCode.OK, response.StatusCode);


        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(10, Helpers.GetProperty(body, "limit").GetInt32());
        Assert.Equal(0, Helpers.GetProperty(body, "offset").GetInt32());
        Assert.True(Helpers.GetProperty(body, "totalCount").GetInt32() >= 1);


        var results = Helpers.GetProperty(body, "results");
        Assert.Equal(JsonValueKind.Array, results.ValueKind);
        var car = results.EnumerateArray()
            .Single(result => Helpers.GetProperty(result, "id").GetInt32() == 1);


        var carLinks = Helpers.GetProperty(car, "links");
        Assert.Contains(
            carLinks.EnumerateArray(),
            link => Helpers.GetProperty(link, "rel").GetString() == "remove-from-wishlist"
                && Helpers.GetProperty(link, "href").GetString() == $"{WishlistEndpoint}/1"
                && Helpers.GetProperty(link, "method").GetString() == "DELETE");
    }


    [Fact]
    public async Task GetCarsFromWishlist_WithLimitAboveMaximum_Returns400()
    {
        using var client = ApiTestClient.Create();
        await Helpers.AuthenticateAsUserAsync(client);


        using var response = await client.GetAsync($"{WishlistEndpoint}?limit=101&offset=0");


        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);


        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = Helpers.GetProperty(body, "errors");
        var limitErrors = Helpers.GetProperty(errors, "Limit");
        Assert.Equal("The field Limit must be between 1 and 100.", limitErrors[0].GetString());
    }


    [Fact]
    public async Task AddCarToWishlist_AsUnauthenticated_Returns401()
    {
        using var client = ApiTestClient.Create();


        using var response = await client.PostAsync($"{WishlistEndpoint}/1", new StringContent(string.Empty));


        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    [Fact]
    public async Task AddCarToWishlist_AsAuthenticated_ReturnsIdAndWishlistLink()
    {
        using var client = ApiTestClient.Create();
        await Helpers.AuthenticateAsUserAsync(client);


        using var response = await client.PostAsync($"{WishlistEndpoint}/1", new StringContent(string.Empty));


        Assert.Equal(HttpStatusCode.OK, response.StatusCode);


        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, Helpers.GetProperty(body, "id").GetInt32());


        var links = Helpers.GetProperty(body, "links");
        Assert.Equal(JsonValueKind.Array, links.ValueKind);
        Assert.Equal(1, links.GetArrayLength());


        var link = links[0];
        Assert.Equal("wishlists/cars", Helpers.GetProperty(link, "rel").GetString());
        Assert.Equal(ApiTestClient.GetAbsoluteUrl(WishlistEndpoint), Helpers.GetProperty(link, "href").GetString());
        Assert.Equal("GET", Helpers.GetProperty(link, "method").GetString());
    }


    [Fact]
    public async Task AddCarToWishlist_ForNonexistentCar_Returns404()
    {
        using var client = ApiTestClient.Create();
        await Helpers.AuthenticateAsUserAsync(client);


        using var response = await client.PostAsync($"{WishlistEndpoint}/500004", new StringContent(string.Empty));


        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }


    [Fact]
    public async Task RemoveCarFromWishlist_AsUnauthenticated_Returns401()
    {
        using var client = ApiTestClient.Create();


        using var response = await client.DeleteAsync($"{WishlistEndpoint}/1");


        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    [Fact]
    public async Task RemoveCarFromWishlist_AsAuthenticated_ReturnsDeletedIdAndWishlistLink()
    {
        using var client = ApiTestClient.Create();
        await Helpers.AuthenticateAsUserAsync(client);


        using var addResponse = await client.PostAsync($"{WishlistEndpoint}/1", new StringContent(string.Empty));
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);


        using var response = await client.DeleteAsync($"{WishlistEndpoint}/1");


        Assert.Equal(HttpStatusCode.OK, response.StatusCode);


        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, Helpers.GetProperty(body, "id").GetInt32());


        var links = Helpers.GetProperty(body, "links");
        Assert.Equal(JsonValueKind.Array, links.ValueKind);
        Assert.Equal(1, links.GetArrayLength());


        var link = links[0];
        Assert.Equal("wishlists/cars", Helpers.GetProperty(link, "rel").GetString());
        Assert.Equal(ApiTestClient.GetAbsoluteUrl(WishlistEndpoint), Helpers.GetProperty(link, "href").GetString());
        Assert.Equal("GET", Helpers.GetProperty(link, "method").GetString());
    }


    [Fact]
    public async Task RemoveCarFromWishlist_AsAuthenticatedForNonexistentCar_Returns404()
    {
        using var client = ApiTestClient.Create();
        await Helpers.AuthenticateAsUserAsync(client);


        using var response = await client.DeleteAsync($"{WishlistEndpoint}/500004");


        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
