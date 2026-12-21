using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BachelorProduct.Api.Services.TokenServices;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;


namespace Tests.Api.Services;


public class JwtServiceTests
{
    private const string SigningKey = "test-signing-key-that-is-at-least-32-bytes-long";
    private const string Issuer = "test-issuer";
    private const string Audience = "test-audience";


    [Fact]
    public void GenerateJwtToken_CreatesTokenWithValidSignatureIssuerAndAudience()
    {
        var service = CreateService(expirationMinutes: 5);


        var token = new JwtSecurityTokenHandler().ReadJwtToken(
            service.GenerateJwtToken(userId: 42, username: "test-user"));


        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };


        new JwtSecurityTokenHandler().ValidateToken(
            token.RawData,
            validationParameters,
            out _);


        Assert.Equal(Issuer, token.Issuer);
        Assert.Equal(Audience, token.Audiences.Single());
        Assert.Equal(SecurityAlgorithms.HmacSha256, token.Header.Alg);
    }


    [Fact]
    public void GenerateJwtToken_ContainsUserClaims()
    {
        var service = CreateService();


        var token = new JwtSecurityTokenHandler().ReadJwtToken(
            service.GenerateJwtToken(userId: 42, username: "test-user"));


        Assert.Equal("42", token.Claims.Single(claim => claim.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal(
            "test-user",
            token.Claims.Single(claim => claim.Type == JwtRegisteredClaimNames.UniqueName).Value);
        Assert.Equal(
            "test-user",
            token.Claims.Single(claim => claim.Type == ClaimTypes.Name).Value);
        Assert.True(Guid.TryParse(
            token.Claims.Single(claim => claim.Type == JwtRegisteredClaimNames.Jti).Value,
            out _));
    }


    [Fact]
    public void GenerateJwtToken_SetsConfiguredExpiration()
    {
        const int expirationMinutes = 15;
        var service = CreateService(expirationMinutes);
        var beforeGeneration = DateTime.UtcNow;


        var token = new JwtSecurityTokenHandler().ReadJwtToken(
            service.GenerateJwtToken(userId: 42, username: "test-user"));


        var afterGeneration = DateTime.UtcNow;


        Assert.InRange(
            token.ValidTo,
            beforeGeneration.AddMinutes(expirationMinutes).AddSeconds(-2),
            afterGeneration.AddMinutes(expirationMinutes).AddSeconds(2));
    }


    [Fact]
    public void GenerateJwtToken_CreatesUniqueTokenIds()
    {
        var service = CreateService();


        var firstToken = new JwtSecurityTokenHandler().ReadJwtToken(
            service.GenerateJwtToken(userId: 42, username: "test-user"));
        var secondToken = new JwtSecurityTokenHandler().ReadJwtToken(
            service.GenerateJwtToken(userId: 42, username: "test-user"));


        var firstJti = firstToken.Claims.Single(claim => claim.Type == JwtRegisteredClaimNames.Jti).Value;
        var secondJti = secondToken.Claims.Single(claim => claim.Type == JwtRegisteredClaimNames.Jti).Value;


        Assert.NotEqual(firstJti, secondJti);
    }


    private static JwtService CreateService(int expirationMinutes = 60)
    {
        return new JwtService(Options.Create(new JwtOptions
        {
            Key = SigningKey,
            Issuer = Issuer,
            Audience = Audience,
            ExpirationMinutes = expirationMinutes
        }));
    }
}


