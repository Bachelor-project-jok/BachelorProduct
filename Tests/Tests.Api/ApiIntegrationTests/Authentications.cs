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
   
}
