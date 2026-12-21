using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BachelorProduct.Api.Services.TokenServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;


namespace Tests.Api.Services.TokenServices.Whitebox;


public class JwtServiceTests
{
    private static readonly string SigningKey = LoadSigningKey();
    private const string Issuer = "test-issuer";
    private const string Audience = "test-audience";
    private const int ExpirationMinutes = 60;


    [Fact]
    public void GenerateJwtToken_UsesHmacSha256()
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);


        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Header.Alg);
    }


    [Fact]
    public void GenerateJwtToken_UsesExpectedClaimTypes()
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);


        Assert.Contains(jwt.Claims, claim =>
            claim.Type == JwtRegisteredClaimNames.Sub && claim.Value == "42");
        Assert.Contains(jwt.Claims, claim =>
            claim.Type == ClaimTypes.Name && claim.Value == "alice");
        Assert.Contains(jwt.Claims, claim =>
            claim.Type == JwtRegisteredClaimNames.Jti && Guid.TryParse(claim.Value, out _));
    }


    [Fact]
    public void GenerateJwtToken_UsesConfiguredUtf8SigningKey()
    {
        var service = CreateService();
        var token = service.GenerateJwtToken(42, "alice");
        var handler = new JwtSecurityTokenHandler();
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false
        };


        var principal = handler.ValidateToken(token, validationParameters, out _);


        Assert.NotNull(principal.Identity);
        Assert.True(principal.Identity.IsAuthenticated);
    }


    private static JwtService CreateService()
    {
        return new JwtService(Options.Create(new JwtOptions
        {
            Key = SigningKey,
            Issuer = Issuer,
            Audience = Audience,
            ExpirationMinutes = ExpirationMinutes
        }));
    }


    private static string LoadSigningKey()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<JwtServiceTests>(optional: true)
            .AddEnvironmentVariables()
            .Build();
        var signingKey = configuration["Jwt:Key"];


        if (string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key must be supplied through local user secrets or the Jwt__Key environment variable and be at least 32 characters long.");
        }


        return signingKey;
    }
}
