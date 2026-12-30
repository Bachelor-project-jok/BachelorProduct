using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;


namespace Tests.Api.ApiIntegrationTests
{
    public class Cars
    {
        private const string CarsEndpoint = "/api/v1/cars";
        private const string word51 = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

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
        [InlineData(10, 0)]
        [InlineData(10, 10)]
        [InlineData(10, 400)]
        public async Task GetAllCars_AsAuthenticated_ReturnsPaginationLinks(int limit, int offset)
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}?limit={limit}&offset={offset}");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var totalCount = Helpers.GetProperty(body, "totalCount").GetInt32();


            var links = Helpers.GetProperty(body, "links");
            Assert.Equal(JsonValueKind.Array, links.ValueKind);


            var rels = links.EnumerateArray()
                .Select(l => Helpers.GetProperty(l, "rel").GetString())
                .ToList();


            Assert.Contains("self", rels);
            Assert.Contains("first", rels);
            Assert.Contains("last", rels);


            if (offset + limit < totalCount)
                Assert.Contains("next", rels);
            else
                Assert.DoesNotContain("next", rels);
        }


        [Fact]
        public async Task GetAllCars_AsAdmin_ReturnsCreateLink()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync(CarsEndpoint);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var links = Helpers.GetProperty(body, "links");
            Assert.Equal(JsonValueKind.Array, links.ValueKind);


            var actualLinks = links.EnumerateArray()
                .Select(link => (
                    Rel: Helpers.GetProperty(link, "rel").GetString(),
                    Href: Helpers.GetProperty(link, "href").GetString(),
                    Method: Helpers.GetProperty(link, "method").GetString()))
                .ToList();


            Assert.Contains(("create", CarsEndpoint, "POST"), actualLinks);
        }


        [Fact]
        public async Task GetAllCars_AsUser_DoesNotReturnCreateLink()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsUserAsync(client);


            using var response = await client.GetAsync(CarsEndpoint);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var links = Helpers.GetProperty(body, "links");
            Assert.Equal(JsonValueKind.Array, links.ValueKind);


            var rels = links.EnumerateArray()
                .Select(l => Helpers.GetProperty(l, "rel").GetString())
                .ToList();


            Assert.DoesNotContain("create", rels);
        }


        [Theory]
        [InlineData(10, 0)]
        [InlineData(1, 0)]
        [InlineData(50, 50)]
        [InlineData(100, 0)]
        //last page
        [InlineData(10, 400)]
        public async Task GetAllCars_AsAuthenticated_ReturnsPaginatedResponse(int limit, int offset)
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}?limit={limit}&offset={offset}");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var returnedCars = Helpers.GetProperty(body, "results");
            Assert.Equal(JsonValueKind.Array, returnedCars.ValueKind);


            var totalCount = Helpers.GetProperty(body, "totalCount").GetInt32();
            var expectedCount = Math.Min(limit, Math.Max(0, totalCount - offset));


            var numOfCars = returnedCars.GetArrayLength();
            Assert.Equal(expectedCount, numOfCars);


            var returnedLimit = Helpers.GetProperty(body, "limit");
            var returnedOffset = Helpers.GetProperty(body, "offset");


            Assert.Equal(limit, returnedLimit.GetInt32());
            Assert.Equal(offset, returnedOffset.GetInt32());
        }

        [Theory]
        [InlineData(101, 0)]
        [InlineData(102, 0)]
        [InlineData(0, 0)]
        [InlineData(-1, 0)]
        public async Task GetAllCars_AsAuthenticated_BadLimit_ReturnsBadRequest(int limit, int offset)
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}?limit={limit}&offset={offset}");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var error = Helpers.GetProperty(body, "errors");
            var limitErrors = Helpers.GetProperty(error, "Limit");


            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(JsonValueKind.Array, limitErrors.ValueKind);
            Assert.Equal(
                "The field Limit must be between 1 and 100.",
                limitErrors[0].GetString());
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
                ("add-to-wishlist", "/api/v1/wishlists/cars/1", "POST"),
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
                [Theory]
        [InlineData(101, 0)]
        [InlineData(102, 0)]
        public async Task GetAllCars_AsAuthenticated_AboveMaxLimit_ReturnsBadRequest(int limit, int offset)
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.GetAsync($"{CarsEndpoint}?limit={limit}&offset={offset}");


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var error = Helpers.GetProperty(body, "errors");
            var limitErrors = Helpers.GetProperty(error, "Limit");


            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(JsonValueKind.Array, limitErrors.ValueKind);
            Assert.Equal(
                "The field Limit must be between 1 and 100.",
                limitErrors[0].GetString());
        }
 [Fact]
        public async Task CreateCar_AsUnauthenticated_Returns401()
        {
            using var client = ApiTestClient.Create();


            using var response = await client.PostAsJsonAsync(CarsEndpoint, new
            {
                manufacturer = "Toyota",
                name = "Corolla",
                price = 25000,
                year = 2024
            });


            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }


        [Fact]
        public async Task CreateCar_AsAuthenticatedUser_Returns403()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsUserAsync(client);


            using var response = await client.PostAsJsonAsync(CarsEndpoint, new
            {
                manufacturer = "Toyota",
                name = "Corolla",
                price = 25000,
                year = 2024
            });


            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }


        [Fact]
        public async Task CreateCar_AsAdminWithInvalidCar_ReturnsFirstValidationError()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.PostAsJsonAsync(CarsEndpoint, new
            {
                manufacturer = "",
                name = "",
                price = 0,
                year = 1800
            });


            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Manufacturer cannot be empty.", Helpers.GetProperty(body, "message").GetString());
        }


        [Theory]
        [InlineData(word51, "Corolla", 25000, 2024, "Manufacturer must be between 2 and 50 characters.")]
        [InlineData("T", "Corolla", 25000, 2024, "Manufacturer must be between 2 and 50 characters.")]
        [InlineData("Toyota", "", 25000, 2024, "Name cannot be empty.")]
        [InlineData("Toyota", word51, 25000, 2024, "Name cannot be longer than 50 characters.")]
        [InlineData("Toyota", "!", 25000, 2024, "Name must contain at least one letter or number.")]
        [InlineData("Toyota", "Corolla", 0, 2024, "Price must be between 1,000 and 1,000,000.")]
        [InlineData("Toyota", "Corolla", 25000, 1800, "Year must be between 1900 and next year.")]
        public async Task CreateCar_AsAdminWithInvalidProperty_ReturnsValidationError(
            string manufacturer,
            string name,
            int price,
            int year,
            string expectedMessage)
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.PostAsJsonAsync(CarsEndpoint, new
            {
                manufacturer,
                name,
                price,
                year
            });


            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(expectedMessage, Helpers.GetProperty(body, "message").GetString());
        }


        [Fact]
        public async Task CreateCar_AsAdminWithMalformedBody_ReturnsBadRequestWithBindingErrors()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            const string malformedBody = "{\n  manufacturer = \"Toyota\",\n  name = \"Corolla\",\n  price = 25000,\n  year = 2024\n}";
            using var content = new StringContent(malformedBody, Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(CarsEndpoint, content);


            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var errors = Helpers.GetProperty(body, "errors");
            var parseErrors = Helpers.GetProperty(errors, "$");
            var carErrors = Helpers.GetProperty(errors, "car");


            Assert.Contains("invalid start of a property name", parseErrors[0].GetString());
            Assert.Equal("The car field is required.", carErrors[0].GetString());
        }


        [Fact]
        public async Task CreateCar_AsAdminWithValidCar_ReturnsCreated()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.PostAsJsonAsync(CarsEndpoint, new
            {
                manufacturer = "Toyota",
                name = "Corolla",
                price = 25000,
                year = 2024
            });


            Assert.Equal(HttpStatusCode.Created, response.StatusCode);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Toyota", Helpers.GetProperty(body, "manufacturer").GetString());
            Assert.Equal("Corolla", Helpers.GetProperty(body, "name").GetString());
            Assert.Equal(25000, Helpers.GetProperty(body, "price").GetDecimal());
            Assert.Equal(2024, Helpers.GetProperty(body, "year").GetInt32());
        }


        [Fact]
        public async Task CreateCar_AsAdminWithValidCar_ReturnsHateoasLinks()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.PostAsJsonAsync(CarsEndpoint, new
            {
                manufacturer = "Toyota",
                name = "Corolla",
                price = 25000,
                year = 2024
            });


            Assert.Equal(HttpStatusCode.Created, response.StatusCode);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var id = Helpers.GetProperty(body, "id").GetInt32();
            Assert.True(id > 0);
            Assert.Equal("Toyota", Helpers.GetProperty(body, "manufacturer").GetString());
            Assert.Equal("Corolla", Helpers.GetProperty(body, "name").GetString());
            Assert.Equal(25000, Helpers.GetProperty(body, "price").GetDecimal());
            Assert.Equal(2024, Helpers.GetProperty(body, "year").GetInt32());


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
                ("self", $"{CarsEndpoint}/{id}", "GET"),
                ("add-to-wishlist", $"/api/v1/wishlists/cars/{id}", "POST"),
                ("update", $"{CarsEndpoint}/{id}", "PUT"),
                ("delete", $"{CarsEndpoint}/{id}", "DELETE")
            ];


            Assert.Equal(expectedLinks.OrderBy(link => link.Rel, StringComparer.Ordinal), actualLinks);
        }


        [Fact]
        public async Task UpdateCar_AsAdmin_ReturnsUpdatedCarWithLinks()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var createResponse = await client.PostAsJsonAsync(CarsEndpoint, new
            {
                manufacturer = "Toyota",
                name = "Corolla",
                price = 25000,
                year = 2024
            });
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);


            var createdBody = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
            var id = Helpers.GetProperty(createdBody, "id").GetInt32();


            using var response = await client.PutAsJsonAsync($"{CarsEndpoint}/{id}", new
            {
                manufacturer = "Honda",
                name = "Civic",
                price = 30000,
                year = 2025
            });


            Assert.Equal(HttpStatusCode.OK, response.StatusCode);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(id, Helpers.GetProperty(body, "id").GetInt32());
            Assert.Equal("Honda", Helpers.GetProperty(body, "manufacturer").GetString());
            Assert.Equal("Civic", Helpers.GetProperty(body, "name").GetString());
            Assert.Equal(30000, Helpers.GetProperty(body, "price").GetDecimal());
            Assert.Equal(2025, Helpers.GetProperty(body, "year").GetInt32());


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
                ("self", $"{CarsEndpoint}/{id}", "GET"),
                ("add-to-wishlist", $"/api/v1/wishlists/cars/{id}", "POST"),
                ("update", $"{CarsEndpoint}/{id}", "PUT"),
                ("delete", $"{CarsEndpoint}/{id}", "DELETE")
            ];


            Assert.Equal(expectedLinks.OrderBy(link => link.Rel, StringComparer.Ordinal), actualLinks);
        }


        [Fact]
        public async Task UpdateCar_AsUnauthenticated_Returns401()
        {
            using var client = ApiTestClient.Create();


            using var response = await client.PutAsJsonAsync($"{CarsEndpoint}/1", new
            {
                manufacturer = "Honda",
                name = "Civic",
                price = 30000,
                year = 2025
            });


            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }


        [Fact]
        public async Task UpdateCar_AsAuthenticatedUser_Returns403()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsUserAsync(client);


            using var response = await client.PutAsJsonAsync($"{CarsEndpoint}/1", new
            {
                manufacturer = "Honda",
                name = "Civic",
                price = 30000,
                year = 2025
            });


            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }


        [Fact]
        public async Task UpdateCar_AsAdminForNonexistentId_Returns404()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.PutAsJsonAsync($"{CarsEndpoint}/500004", new
            {
                manufacturer = "Honda",
                name = "Civic",
                price = 30000,
                year = 2025
            });


            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }


        [Fact]
        public async Task DeleteCar_AsAdmin_ReturnsDeletedIdAndCarsLink()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var createResponse = await client.PostAsJsonAsync(CarsEndpoint, new
            {
                manufacturer = "Toyota",
                name = "Corolla",
                price = 25000,
                year = 2024
            });
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);


            var createdBody = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
            var id = Helpers.GetProperty(createdBody, "id").GetInt32();


            using var response = await client.DeleteAsync($"{CarsEndpoint}/{id}");


            Assert.Equal(HttpStatusCode.OK, response.StatusCode);


            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(id, Helpers.GetProperty(body, "id").GetInt32());


            var links = Helpers.GetProperty(body, "links");
            Assert.Equal(JsonValueKind.Array, links.ValueKind);
            Assert.Equal(1, links.GetArrayLength());


            var link = links[0];
            Assert.Equal("cars", Helpers.GetProperty(link, "rel").GetString());
            Assert.Equal(ApiTestClient.GetAbsoluteUrl(CarsEndpoint), Helpers.GetProperty(link, "href").GetString());
            Assert.Equal("GET", Helpers.GetProperty(link, "method").GetString());
        }


        [Fact]
        public async Task DeleteCar_AsUnauthenticated_Returns401()
        {
            using var client = ApiTestClient.Create();


            using var response = await client.DeleteAsync($"{CarsEndpoint}/1");


            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }


        [Fact]
        public async Task DeleteCar_AsAuthenticatedUser_Returns403()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsUserAsync(client);


            using var response = await client.DeleteAsync($"{CarsEndpoint}/1");


            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }


        [Fact]
        public async Task DeleteCar_AsAdminForNonexistentId_Returns404()
        {
            using var client = ApiTestClient.Create();
            await Helpers.AuthenticateAsAdminAsync(client);


            using var response = await client.DeleteAsync($"{CarsEndpoint}/999999999");


            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }


    }
}
