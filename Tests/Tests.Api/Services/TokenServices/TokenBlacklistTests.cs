using BachelorProduct.Api.Services.TokenServices;
using Microsoft.EntityFrameworkCore;


namespace Tests.Api.Services.TokenServices;


public sealed class TokenBlacklistTests
{
    // Black-box tests
    [Fact]
    public async Task RevokeAsync_AddsTokenThatIsCurrentlyRevoked()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        await blacklist.RevokeAsync("token-1", DateTime.UtcNow.AddMinutes(5));


        Assert.True(await blacklist.IsRevokedAsync("token-1"));
    }


    [Fact]
    public async Task IsRevokedAsync_ReturnsFalseForUnknownToken()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        var isRevoked = await blacklist.IsRevokedAsync("unknown-token");


        Assert.False(isRevoked);
    }


    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RevokeAsync_WithEmptyOrWhitespaceJti_ThrowsArgumentException(string jti)
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        await Assert.ThrowsAsync<ArgumentException>(() =>
            blacklist.RevokeAsync(jti, DateTime.UtcNow.AddMinutes(5)));
    }


    [Fact]
    public async Task RevokeAsync_WithNullJti_ThrowsArgumentNullException()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            blacklist.RevokeAsync(null!, DateTime.UtcNow.AddMinutes(5)));
    }


    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task IsRevokedAsync_WithEmptyOrWhitespaceJti_ThrowsArgumentException(string jti)
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        await Assert.ThrowsAsync<ArgumentException>(() =>
            blacklist.IsRevokedAsync(jti));
    }


    [Fact]
    public async Task IsRevokedAsync_WithNullJti_ThrowsArgumentNullException()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            blacklist.IsRevokedAsync(null!));
    }


    [Fact]
    public async Task IsRevokedAsync_ReturnsFalseForExpiredToken()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        await blacklist.RevokeAsync("expired-token", DateTime.UtcNow.AddMinutes(-1));


        Assert.False(await blacklist.IsRevokedAsync("expired-token"));
    }


    [Fact]
    public async Task RevokeAsync_UpdatesAnExistingToken()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        await blacklist.RevokeAsync("token-1", DateTime.UtcNow.AddMinutes(5));


        Assert.True(await blacklist.IsRevokedAsync("token-1"));


        await blacklist.RevokeAsync("token-1", DateTime.UtcNow.AddMinutes(-1));


        Assert.False(await blacklist.IsRevokedAsync("token-1"));
    }


    [Fact]
    public async Task IsRevokedAsync_DoesNotAffectOtherTokens()
    {
        await using var database = await TestDatabase.CreateAsync();
        var blacklist = new TokenBlacklist(database.Context);


        await blacklist.RevokeAsync("token-a", DateTime.UtcNow.AddMinutes(10));


        Assert.False(await blacklist.IsRevokedAsync("token-b"));
    }


    // White-box tests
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

