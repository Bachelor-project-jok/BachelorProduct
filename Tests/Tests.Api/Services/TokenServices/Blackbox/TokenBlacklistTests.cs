using BachelorProduct.Api.Services.TokenServices;
using Tests.Api.Services.TokenServices;


namespace Tests.Api.Services.TokenServices.Blackbox;


public sealed class TokenBlacklistTests
{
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


}
