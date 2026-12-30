# Token service tests


Black-box tests check observable behavior. White-box tests check
implementation details, such as dependency interactions and resource cleanup.


## Run all service tests


From the repository root, run all four suites, including their black-box and
white-box sections:


```powershell
dotnet test .\Tests\Tests.Api\Tests.Api.csproj --filter "FullyQualifiedName~Tests.Api.Services.TokenServices"
```


## JwtService


[JwtServiceTests.cs](JwtServiceTests.cs) contains both the black-box and
white-box tests.


### Black-box behavior


- Generates a non-empty, readable JWT for several valid user IDs and usernames.
- Includes the configured issuer and audience, the expected user ID and username,
  and a non-empty `jti`.
- Sets expiration within the configured time window and generates distinct tokens
  for repeated calls with the same inputs.
- Passes validation with the configured issuer, audience, lifetime, and signing
  key; fails signature validation with a different key.
- Rejects empty or whitespace-only usernames, non-positive user IDs, and short,
  empty, or null signing keys.


### White-box behavior


- Uses the `HS256` signing algorithm (HMAC-SHA256).
- Uses the expected claim types for the subject, username, and JWT ID, and emits a
  JWT ID that parses as a GUID.
- Signs the token with the configured key encoded as UTF-8.


### Signing-key setup


For tests that use a valid signing key, supply a test-only key of at least
32 characters through the `Jwt:Key` user secret or the `Jwt__Key` environment
variable.


## TokenBlacklist


[TokenBlacklistTests.cs](TokenBlacklistTests.cs) contains both the black-box
and white-box tests.


### Black-box behavior


- Reports tokens with a future expiration as revoked and unknown or expired
  tokens as not revoked.
- Updates revocation status when the same token is revoked again, without
  affecting other tokens.
- Rejects null, empty, or whitespace-only token IDs in revocation and lookup.


### White-box behavior


- Normalizes expiration values to UTC.
- Updates an existing entry rather than inserting a duplicate.
- Excludes tokens whose expiration has already passed.


### Database setup


Each test uses the shared [SQLite helper](Helpers.cs) to create an isolated
in-memory database. The connection stays open until the test ends, and no
application data is used.


## ExpiredTokenCleanupService


[ExpiredTokenCleanupServiceTests.cs](ExpiredTokenCleanupServiceTests.cs)
contains both the black-box and white-box tests.


### Black-box behavior


The component test seeds an isolated in-memory SQLite database with expired
and unexpired revoked tokens. It starts the service, uses the first cleanup
log as a completion signal, then stops the service and queries through a
fresh context to verify that only the unexpired token remains.


### White-box behavior


The unit tests use a stub scope factory and no database. They verify that
the service disposes the scope when context resolution fails and logs the
original exception when scope creation fails.


### Service lifecycle


The helper uses the public `StartAsync` and `StopAsync` methods with bounded
waits. No running API, visibility changes, or arbitrary sleeps are needed.



