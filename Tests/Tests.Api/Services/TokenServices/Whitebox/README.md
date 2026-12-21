# White-box tests


White-box tests verify implementation-specific details that are not necessary
for validating the public behavior of the services.


## JwtService


`JwtService` does not currently contain conditional branches. Its white-box
tests therefore focus on the security-sensitive details of JWT construction.


### Successful behavior


- Verify that the `HmacSha256` signing algorithm is selected.
- Verify that the expected JWT claim types are used.
- Verify that the configured signing key can validate the generated token.


### Failure behavior


Input validation and token-validation failure paths are covered by the
black-box tests because they describe the externally observable service
contract.


## TokenBlacklist


The white-box tests focus on implementation details of how `TokenBlacklist`
persists and evaluates revocation entries.


### Successful behavior


- `RevokeAsync_StoresExpirationAsUtc` verifies that expiration values are
  normalized with `ToUniversalTime()` before they are stored.
- `RevokeAsync_UpdatesExistingEntityInsteadOfAddingDuplicate` verifies that a
  second revocation for the same JTI updates the existing entity rather than
  inserting another row.


### Failure and boundary behavior


- `IsRevokedAsync_RequiresExpirationToBeAfterCurrentTime` verifies the strict
  `ExpiresAt > DateTime.UtcNow` comparison, so an expired entry is not active.


Input validation and externally observable revocation behavior are covered by
the black-box tests. These tests use an isolated SQLite in-memory database for
each test, allowing persisted entities and their exact values to be inspected
without affecting application data.



## Running the tests


From the repository root, run all white-box tests with:


```powershell
dotnet test Tests\Tests.Api\Tests.Api.csproj --filter "FullyQualifiedName~Tests.Api.Services.TokenServices.Whitebox"
```


This filter selects every test whose namespace belongs to the `Whitebox`
directory, including both `JwtServiceTests` and `TokenBlacklistTests`.
