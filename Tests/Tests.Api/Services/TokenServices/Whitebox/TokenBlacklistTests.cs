using BachelorProduct.Api.Services.TokenServices;
using Microsoft.EntityFrameworkCore;
using Tests.Api.Services.TokenServices;


namespace Tests.Api.Services.TokenServices.Whitebox;


public sealed class TokenBlacklistTests
{
    [Fact]
    public async Task RevokeAsync_StoresExpirationAsUtc()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);
        var localExpiration = DateTime.SpecifyKind(
            new DateTime(2030, 1, 2, 3, 4, 5),
            DateTimeKind.Local);


        await blacklist.RevokeAsync("token-1", localExpiration);


        var storedToken = await database.Context.RevokedTokens.SingleAsync();
        Assert.Equal(localExpiration.ToUniversalTime(), storedToken.ExpiresAt);
        Assert.Equal(DateTimeKind.Utc, storedToken.ExpiresAt.Kind);
    }


    [Fact]
    public async Task RevokeAsync_UpdatesExistingEntityInsteadOfAddingDuplicate()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);
        var initialExpiration = DateTime.UtcNow.AddMinutes(5);
        var updatedExpiration = DateTime.UtcNow.AddMinutes(10);


        await blacklist.RevokeAsync("token-1", initialExpiration);
        await blacklist.RevokeAsync("token-1", updatedExpiration);


        var storedTokens = await database.Context.RevokedTokens.ToListAsync();
        Assert.Single(storedTokens);
        Assert.Equal(updatedExpiration, storedTokens[0].ExpiresAt);
    }


    [Fact]
    public async Task IsRevokedAsync_RequiresExpirationToBeAfterCurrentTime()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);
        var expiredAt = DateTime.UtcNow.AddMilliseconds(-1);


        await blacklist.RevokeAsync("token-1", expiredAt);


        Assert.False(await blacklist.IsRevokedAsync("token-1"));
    }


}
