# Black-box tests


Black-box tests verify the externally observable behavior of the token
services without depending on their internal implementation.


## JwtService


### Successful behavior


- Verify that token generation returns a non-empty, readable JWT.
- Verify that the token expiration matches the configured expiration period.
- Verify issuer, audience, user ID, username, and `jti` values.
- Verify multiple valid input combinations with parameterized tests.
- Verify that a token is accepted by validation using the configured issuer,
  audience, lifetime, and signing key.
- Verify that generating tokens with the same inputs produces different
  tokens because each token receives a unique `jti`.


### Failure behavior


- Verify that validation fails when a different signing key is used.
- Verify that token generation rejects short, empty, or null signing keys.
- Verify that empty, whitespace-only, or null usernames are rejected.
- Verify that zero and negative user IDs are rejected.


## TokenBlacklist


### Successful and boundary behavior


- Verify that an unknown token is not revoked.
- Verify that a token with a future expiration is considered revoked.
- Verify that an expired token is no longer considered revoked.
- Verify that revoking the same token again updates its revocation status
  instead of creating a second active entry.
- Verify that revoking one token does not affect another token.


### Failure behavior


- Verify that null or whitespace-only JTIs are rejected by both revocation and
  lookup operations.


An already-expired timestamp is not rejected as invalid input. It is stored
normally, but `IsRevokedAsync` returns `false` because the expiration is no
longer in the future. This allows requests containing expired tokens to be
handled consistently.


### Test database


The `TokenBlacklist` tests use an SQLite in-memory database instead of the
application database. Each test creates a dedicated `SqliteConnection` with
`Data Source=:memory:` and opens the connection before creating the
`AppDbContext`.


The context is configured with `UseSqlite(connection)`, and
`Database.EnsureCreatedAsync()` creates the EF Core schema for that test.
The connection must remain open for the entire test because the SQLite
in-memory database exists only while its connection is open.


The database wrapper is disposed at the end of each test. It disposes the
`AppDbContext` first and then the SQLite connection, ensuring that every test
starts with an isolated, empty database and does not affect application data.


Each test owns its database lifetime:


```csharp
await using var database = await TestDatabase.CreateAsync();
var blacklist = new TokenBlacklist(database.Context);
```




## ExpiredTokenCleanupService
As this runc in a background process this id difficult to test, we could extract the logic in try of th ExecuteAsync(), However thet function would be private or internal, we should not change visibility just so we can test it. However one could add this to APIs csproj:
```csharp
<ItemGroup> <InternalsVisibleTo Include="BachelorProduct.Tests" /> </ItemGroup>
```
I want to ask arturo if this alloud


## Running the tests


From the repository root, run all black-box tests with:


```powershell
dotnet test Tests\Tests.Api\Tests.Api.csproj --filter "FullyQualifiedName~Tests.Api.Services.TokenServices.Blackbox"
```


This filter selects every test whose namespace belongs to the `Blackbox`
directory, including both `JwtServiceTests` and `TokenBlacklistTests`.

