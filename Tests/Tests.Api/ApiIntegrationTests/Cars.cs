using System.Net;
using System.Net.Http.Json;
using System.Text.Json;


namespace Tests.Api.ApiIntegrationTests
{
    public class Cars
    {
        private const string CarsEndpoint = "/api/v1/cars";


        [Fact]
        public async Task GetAllCars_AsAuthenticated_ReturnsOk()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync(CarsEndpoint);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }


        [Fact]
        public async Task GetAllCars_AsAuthenticated_ReturnsCarProperties()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync(CarsEndpoint);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();


            var returnedCars = Helpers.GetProperty(body, "results");


            var car = returnedCars[0];


            Assert.Equal(1, Helpers.GetProperty(car, "id").GetInt32());
            Assert.Equal("Audi", Helpers.GetProperty(car, "manufacturer").GetString());
            Assert.Equal("A4", Helpers.GetProperty(car, "name").GetString());
            Assert.Equal(200000, Helpers.GetProperty(car, "price").GetDecimal());
            Assert.Equal(2023, Helpers.GetProperty(car, "year").GetInt32());
            Assert.Equal(JsonValueKind.Array, Helpers.GetProperty(car, "links").ValueKind);
        }


        [Theory]
        [InlineData(1, 10)]
        [InlineData(2, 10)]
        [InlineData(41, 10)]
        public async Task GetAllCars_AsAuthenticated_ReturnsPaginationLinks(int page, int pageSize)
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}?page={page}&pageSize={pageSize}");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var totalPages = Helpers.GetProperty(body, "totalPages").GetInt32();


            var links = Helpers.GetProperty(body, "links");
            Assert.Equal(JsonValueKind.Array, links.ValueKind);


            var rels = links.EnumerateArray()
                .Select(l => Helpers.GetProperty(l, "rel").GetString())
                .ToList();


            Assert.Contains("self", rels);
            Assert.Contains("first", rels);
            Assert.Contains("last", rels);


            if (page < totalPages)
                Assert.Contains("next", rels);
            else
                Assert.DoesNotContain("next", rels);
        }


        [Theory]
        [InlineData(1, 10)]
        [InlineData(1, 1)]
        [InlineData(2, 50)]
        [InlineData(1, 100)]
        //last page
        [InlineData(41, 10)]
        public async Task GetAllCars_AsAuthenticated_ReturnsPaginatedResponse(int page, int pageSize)
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}?page={page}&pageSize={pageSize}");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var returnedCars = Helpers.GetProperty(body, "results");
            Assert.Equal(JsonValueKind.Array, returnedCars.ValueKind);


            var totalCount = Helpers.GetProperty(body, "totalCount").GetInt32();
            var expectedCount = Math.Min(pageSize, Math.Max(0, totalCount - (page - 1) * pageSize));


            var numOfCars = returnedCars.GetArrayLength();
            Assert.Equal(expectedCount, numOfCars);


            var returnedPage = Helpers.GetProperty(body, "page");
            var returnedPageSize = Helpers.GetProperty(body, "pageSize");


            Assert.Equal(page, returnedPage.GetInt32());
            Assert.Equal(pageSize, returnedPageSize.GetInt32());
        }

        [Theory]
        [InlineData(1, 101)]
        [InlineData(1, 102)]
        [InlineData(1, 0)]
        [InlineData(1, -1)]
        public async Task GetAllCars_AsAuthenticated_BadPageSize_ReturnsBadRequest(int page, int pageSize)
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}?page={page}&pageSize={pageSize}");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var error = Helpers.GetProperty(body, "errors");
            var pageSizeErrors = Helpers.GetProperty(error, "PageSize");


            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(JsonValueKind.Array, pageSizeErrors.ValueKind);
            Assert.Equal(
                "The field PageSize must be between 1 and 100.",
                pageSizeErrors[0].GetString());
        }




        [Fact]
        public async Task GetCarById_AsAuthenticated_Returns200()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}/1");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }


        [Fact]
        public async Task GetCarById_AsAuthenticated_ReturnsCarProperties()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}/1");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(1, Helpers.GetProperty(body, "id").GetInt32());
            Assert.Equal("Audi", Helpers.GetProperty(body, "manufacturer").GetString());
            Assert.Equal("A4", Helpers.GetProperty(body, "name").GetString());
            Assert.Equal(200000, Helpers.GetProperty(body, "price").GetDecimal());
            Assert.Equal(2023, Helpers.GetProperty(body, "year").GetInt32());
        }


        [Fact]
        public async Task GetCarById_AsAuthenticated_ReturnsAnotherCarProperties()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}/2");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(2, Helpers.GetProperty(body, "id").GetInt32());
            Assert.Equal("BMW", Helpers.GetProperty(body, "manufacturer").GetString());
            Assert.Equal("X5", Helpers.GetProperty(body, "name").GetString());
            Assert.Equal(250000, Helpers.GetProperty(body, "price").GetDecimal());
            Assert.Equal(2020, Helpers.GetProperty(body, "year").GetInt32());
        }


        [Fact]
        public async Task GetCarById_AsAuthenticated_ReturnsCarLinks()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}/1");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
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
                ("add-to-wishlist", "/api/v1/wishlist/cars/1", "POST"),
                ("delete", $"{CarsEndpoint}/1", "DELETE"),
                ("self", $"{CarsEndpoint}/1", "GET"),
                ("update", $"{CarsEndpoint}/1", "PUT")
            ];


            Assert.Equal(expectedLinks, actualLinks);
        }


        [Fact]
        public async Task GetCarById_AsUnauthenticated_Returns401()
        {
            using var client = ApiTestClient.Create();


            using var response = await client.GetAsync($"{CarsEndpoint}/1");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }


        [Fact]
        public async Task GetCarById_IdDoesntExist_Returns404()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}/500004");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }


        [Fact]
        public async Task GetAllCars_AsUnauthenticated_Returns401()
        {
            using var client = ApiTestClient.Create();


            using var response = await client.GetAsync(CarsEndpoint);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}
