using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BachelorProduct.Api.Services.TokenServices;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using static Tests.Api.Services.TokenServices.JwtServiceTestHelpers;


namespace Tests.Api.Services.TokenServices.Blackbox;


public class JwtServiceTests
{
    [Fact]
    public void GenerateJwtToken_ReturnsReadableJwt()
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice");


        Assert.False(string.IsNullOrWhiteSpace(token));
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal(3, jwt.RawData.Split('.').Length);
    }


    [Theory]
    [InlineData(42, "alice")]
    [InlineData(84, "bob")]
    [InlineData(1001, "charlie")]
    public void GenerateJwtToken_ContainsExpectedValues(int userId, string username)
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(userId, username);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);


        Assert.Equal(userId.ToString(), jwt.Subject);
        Assert.Equal(username, jwt.Claims.Single(claim => claim.Type == ClaimTypes.Name).Value);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Id));
        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Equal(Audience, jwt.Audiences.Single());
    }


    [Fact]
    public void GenerateJwtToken_SetsExpirationWithinConfiguredWindow()
    {
        var beforeGeneration = DateTime.UtcNow;
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice");
        var afterGeneration = DateTime.UtcNow;
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);


        Assert.InRange(
            jwt.ValidTo,
            beforeGeneration.AddMinutes(ExpirationMinutes).AddSeconds(-1),
            afterGeneration.AddMinutes(ExpirationMinutes).AddSeconds(1));
    }


    [Fact]
    public void GenerateJwtToken_ProducesTokenAcceptedByConfiguredValidation()
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice");
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(1)
        };


        var principal = new JwtSecurityTokenHandler().ValidateToken(
            token,
            validationParameters,
            out _);


        Assert.Equal("alice", principal.FindFirstValue(ClaimTypes.Name));
    }


    [Fact]
    public void GenerateJwtToken_WithWrongSigningKey_FailsValidation()
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice");
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("wrong-signing-key-that-is-long-enough-123")),
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(1)
        };


        Assert.Throws<SecurityTokenSignatureKeyNotFoundException>(() =>
            new JwtSecurityTokenHandler().ValidateToken(token, validationParameters, out _));
    }


    [Fact]
    public void GenerateJwtToken_GeneratesUniqueTokensForSameInput()
    {
        var service = CreateService();


        var firstToken = service.GenerateJwtToken(42, "alice");
        var secondToken = service.GenerateJwtToken(42, "alice");


        Assert.NotEqual(firstToken, secondToken);
    }


    [Fact]
    public void GenerateJwtToken_WithEmptyUsername_ThrowsArgumentException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentException>(() => service.GenerateJwtToken(42, string.Empty));
    }


    [Fact]
    public void GenerateJwtToken_WithWhitespaceUsername_ThrowsArgumentException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentException>(() => service.GenerateJwtToken(42, "   "));
    }


    [Fact]
    public void GenerateJwtToken_WithZeroUserId_ThrowsArgumentOutOfRangeException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentOutOfRangeException>(() => service.GenerateJwtToken(0, "alice"));
    }


    [Fact]
    public void GenerateJwtToken_WithNegativeUserId_ThrowsArgumentOutOfRangeException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentOutOfRangeException>(() => service.GenerateJwtToken(-1, "alice"));
    }


    [Fact]
    public void GenerateJwtToken_WithTooShortSigningKey_ThrowsArgumentOutOfRangeException()
    {
        var service = new JwtService(Options.Create(new JwtOptions
        {
            Key = "too-short-key",
            Issuer = Issuer,
            Audience = Audience,
            ExpirationMinutes = ExpirationMinutes
        }));


        Assert.Throws<ArgumentOutOfRangeException>(() => service.GenerateJwtToken(42, "alice"));
    }


    [Fact]
    public void GenerateJwtToken_WithNullSigningKey_ThrowsArgumentNullException()
    {
        var service = new JwtService(Options.Create(new JwtOptions
        {
            Key = null!,
            Issuer = Issuer,
            Audience = Audience,
            ExpirationMinutes = ExpirationMinutes
        }));


        Assert.Throws<ArgumentNullException>(() => service.GenerateJwtToken(42, "alice"));
    }


    [Fact]
    public void GenerateJwtToken_WithEmptySigningKey_ThrowsArgumentException()
    {
        var service = new JwtService(Options.Create(new JwtOptions
        {
            Key = string.Empty,
            Issuer = Issuer,
            Audience = Audience,
            ExpirationMinutes = ExpirationMinutes
        }));


        Assert.Throws<ArgumentException>(() => service.GenerateJwtToken(42, "alice"));
    }


}
