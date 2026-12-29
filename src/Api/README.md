# API configuration


## Choose the worker transport

Set `Transport` under `Worker` in `src/Api/appsettings.json`:

| Transport | Value |
| --- | --- |
| gRPC | `gRPC` |
| Named pipes | `NamedPipes` |
| WebSockets | `WebSockets` |

Write the value exactly as shown, including capital letters, then restart the API.
The API does not start if the value is misspelled.


## JWT configuration
Creating, updating and deleting cars in `CarsController` requires the admin role. These endpoints use
`[Authorize(Roles = "admin")]`, which checks that the JWT contains the claim `role: admin`.

- The DLL decides each user's role. `user1` has the role `admin`, and the other users have the role `user`.
- When a user logs in, the worker returns the role from the DLL, and `JwtService` adds it to the token.
- The role is case-sensitive, so write `admin` with a lowercase a.
- A logged-in user without the admin role gets 403 Forbidden. A request without a valid token gets 401 Unauthorized.

All logged-in users can view cars.

example on how to make it need a valid token:
```csharp
[HttpGet("cars")]
[Authorize]
[ProducesResponseType(typeof(GetCarsReply), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
[ResponseCache(NoStore = true)]
public async Task<IActionResult> GetCars(CancellationToken cancellationToken)
{
    try
    {
        var reply = await _workerClient.GetCarsAsync(cancellationToken);
        return Ok(reply);
    }
    catch (RpcException exception) when (exception.StatusCode == Grpc.Core.StatusCode.Unavailable)
    {
        return WorkerUnavailable(exception);
    }
}
```

The API creates a JWT after a successful login. The JWT contains the user's
ID, username and role. It is signed with the configured `Jwt:Key`.


The key must not be stored in `appsettings.json` or committed to source
control. The application reads configuration through `IOptions<JwtOptions>`,
so the same published application can run in different environments without
changing the code. Each environment supplies its own key through an
appropriate configuration provider.


The non-secret JWT settings are kept in `appsettings.json`:


```json
"Jwt": {
  "Issuer": "BachelorProduct.Api",
  "Audience": "BachelorProduct.Client",
  "ExpirationMinutes": 60
}
```


The signing key must be at least 32 characters long.


### Local development


This project is configured to use .NET User Secrets for local development.
From the `src/Api` directory, set a local key with:


```powershell
dotnet user-secrets set "Jwt:Key" "local-secret-key-at-least-32-characters"
```


User Secrets are stored outside the project directory and are not committed
to Git. To check that the setting exists without adding it to a project file,
run:


```powershell
dotnet user-secrets list
```


### Production


For production, configure the secret through the hosting platform, deployment
pipeline, or secret manager. With environment variables, use:


```text
Jwt__Key=production-secret-key-at-least-32-characters
```


The double underscore represents the nested `Jwt:Key` configuration path.
For example, on Windows PowerShell:


```powershell
$env:Jwt__Key = "production-secret-key-at-least-32-characters"
dotnet BachelorProduct.Api.dll
```


On Linux:


```bash
export Jwt__Key="production-secret-key-at-least-32-characters"
dotnet BachelorProduct.Api.dll
```


No code change is required when publishing the application. ASP.NET Core
combines the committed non-secret settings with the environment-specific
secret at runtime. The application validates the JWT configuration at startup
and fails explicitly if the signing key is missing or too short.


## CORS
allows any header and method to localhost:3000

## IHtmlSanitizer
NuGet package that removes dangerous HTML, such as `<script>`, from input.

It is used in `CarService`. `CleanCar` cleans the manufacturer and name when a car is created or updated:
```csharp
private void CleanCar(Car car)
{
    car.Manufacturer = _sanitizer.Sanitize(car.Manufacturer);
    car.Name = _sanitizer.Sanitize(car.Name);
}
```
`CleanCar` runs before `CheckCar`, so a name that is empty after cleaning is rejected with 400 Bad Request.

## Caching
Only some get endpoints allows cashing, duration is in seconds so 30 minutes and locations specifies who is allowed to change, in this case it is the client

## Pagination
`GET /api/v1/cars` and `GET /api/v1/wishlists/cars` return one page of cars at a time:

```
GET /api/v1/cars?limit=10&offset=10
```

| Parameter | Meaning | Default | Allowed values |
| --- | --- | --- | --- |
| `limit` | How many cars to return | 10 | 1 to 100 |
| `offset` | How many cars to skip | 0 | 0 to 1,000,000 |

Example response:
```json
{
  "results": [
    { "id": 1008, "manufacturer": "Volvo", "name": "V60", "price": 250000, "year": 2020 }
  ],
  "limit": 10,
  "offset": 10,
  "totalCount": 403,
  "page": 2,
  "totalPages": 41
}
```

- `results` contains the cars on the requested page. The example shows only one of them.
- `totalCount` is the number of cars on all pages together.
- A value outside the allowed range returns 400 Bad Request.
- `page` and `totalPages` are calculated from `limit`, `offset` and `totalCount`.
- An `offset` after the last car returns 200 OK with an empty `results` list.
- The response and each car also contain `links`, see [HATEOAS](#hateoas).

## HATEOAS
`GET /api/v1/cars` and `GET /api/v1/wishlists/cars` return links to the other pages, so the frontend does not
have to build the URLs itself. This is the end of the response for page 2 of 41:

```json
"links": [
  { "rel": "self", "href": "/api/v1/cars?limit=10&offset=10", "method": "GET" },
  { "rel": "first", "href": "/api/v1/cars?limit=10&offset=0", "method": "GET" },
  { "rel": "prev", "href": "/api/v1/cars?limit=10&offset=0", "method": "GET" },
  { "rel": "next", "href": "/api/v1/cars?limit=10&offset=20", "method": "GET" },
  { "rel": "last", "href": "/api/v1/cars?limit=10&offset=400", "method": "GET" }
]
```

| Link | Leads to | Included |
| --- | --- | --- |
| `self` | The current page | Always |
| `first` | The first page | When the list is not empty |
| `prev` | The page before | When the list is not empty and `offset` is higher than 0 |
| `next` | The page after | When there are more pages |
| `last` | The last page | When the list is not empty |
| `create` | Creating a car, `POST /api/v1/cars` | Only for the admin, and not in the wishlist |

- `href` does not include the API's address. The frontend must put it in front, for example `http://localhost:5074`.
- If `offset` is after the last car, `prev` leads to the last page.
- `PaginationLinks` in `src/Api/Services/Helpers` builds the page links, and `CarService` adds `create`.

### Links after login
A successful login returns `links` together with the token, so the frontend only needs to know the login URL:

| Link | Request |
| --- | --- |
| `cars` | `GET /api/v1/cars` |
| `wishlist` | `GET /api/v1/wishlists/cars` |
| `logout` | `POST /api/v1/authentications/tokens/{jwtId}` |

- `LoginLinks` in `src/Api/Services/Helpers` builds these links.

### Links on each car
Each car in `GET /api/v1/cars`, `GET /api/v1/cars/{id}` and `GET /api/v1/wishlists/cars` also has `links`.
They tell the frontend which buttons to show for that car:

| Link | Request | Included |
| --- | --- | --- |
| `self` | `GET /api/v1/cars/{id}` | Always |
| `add-to-wishlist` | `POST /api/v1/wishlists/cars/{id}` | Everywhere except in the wishlist |
| `remove-from-wishlist` | `DELETE /api/v1/wishlists/cars/{id}` | Only in the wishlist |
| `update` | `PUT /api/v1/cars/{id}` | Only for the admin, and not in the wishlist |
| `delete` | `DELETE /api/v1/cars/{id}` | Only for the admin, and not in the wishlist |

- The API still checks the admin role when a car is updated or deleted, even if the link is hidden.
- `add-to-wishlist` is also included when the car is already in the user's wishlist. Adding it again changes nothing.
- `CarLinks` in `src/Api/Services/Helpers` builds these links.
