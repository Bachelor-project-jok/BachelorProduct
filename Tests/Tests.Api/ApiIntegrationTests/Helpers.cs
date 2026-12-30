using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;


namespace Tests.Api.ApiIntegrationTests;


internal static class Helpers
{
    internal static Task<HttpResponseMessage> LoginAsync(string username, string password, HttpClient client) =>
        client.PostAsJsonAsync("/api/v1/Authentications/tokens", new
        {
            username,
            password
        });


    internal static async Task AuthenticateAsAdminAsync(HttpClient client)
    {
        using var response = await LoginAsync("user1", "password1", client);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);


        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token), "Admin login did not return a bearer token.");


        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
    internal static async Task AuthenticateAsUserAsync(HttpClient client)
    {
        using var response = await LoginAsync("user2", "password2", client);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);


        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token), "User login did not return a bearer token.");


        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
    internal static JsonElement GetProperty(JsonElement body, string name)
    {
        Assert.True(body.TryGetProperty(name, out var value),
            $"Response JSON did not contain a '{name}' property.");
        return value;
    }
}


internal static class ApiTestClient
{
    private static readonly Uri BaseAddress = new("https://localhost:7124");

    internal static string GetAbsoluteUrl(string path) => new Uri(BaseAddress, path).AbsoluteUri;

    internal static HttpClient Create() =>
        new(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = BaseAddress
        };
}
