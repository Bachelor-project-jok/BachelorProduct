using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BachelorProduct.Api.Services.TokenServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;


namespace Tests.Api.Services.TokenServices;


public class JwtServiceTests
{
    private const string Issuer = "test-issuer";
    private const string Audience = "test-audience";
    private const int ExpirationMinutes = 60;
    private static readonly Lazy<string> SigningKey = new(LoadSigningKey);


    // Black-box tests
    [Fact]
    public void GenerateJwtToken_ReturnsReadableJwt()
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice", "admin");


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


        var token = service.GenerateJwtToken(userId, username, "admin");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);


        Assert.Equal(userId.ToString(), jwt.Subject);
        Assert.Equal(username, jwt.Claims.Single(claim => claim.Type == ClaimTypes.Name).Value);
        Assert.Equal("admin", jwt.Claims.Single(claim => claim.Type == "role").Value);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Id));
        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Equal(Audience, jwt.Audiences.Single());
    }


    [Fact]
    public void GenerateJwtToken_SetsExpirationWithinConfiguredWindow()
    {
        var beforeGeneration = DateTime.UtcNow;
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice", "admin");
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


        var token = service.GenerateJwtToken(42, "alice", "admin");
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey.Value)),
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


        var token = service.GenerateJwtToken(42, "alice", "admin");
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


        var firstToken = service.GenerateJwtToken(42, "alice", "admin");
        var secondToken = service.GenerateJwtToken(42, "alice", "admin");


        Assert.NotEqual(firstToken, secondToken);
    }


    [Fact]
    public void GenerateJwtToken_WithEmptyUsername_ThrowsArgumentException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentException>(() => service.GenerateJwtToken(42, string.Empty, "admin"));
    }


    [Fact]
    public void GenerateJwtToken_WithWhitespaceUsername_ThrowsArgumentException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentException>(() => service.GenerateJwtToken(42, "   ", "admin"));
    }


    [Fact]
    public void GenerateJwtToken_WithEmptyRole_ThrowsArgumentException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentException>(() => service.GenerateJwtToken(42, "alice", string.Empty));
    }


    [Fact]
    public void GenerateJwtToken_WithZeroUserId_ThrowsArgumentOutOfRangeException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentOutOfRangeException>(() => service.GenerateJwtToken(0, "alice", "admin"));
    }


    [Fact]
    public void GenerateJwtToken_WithNegativeUserId_ThrowsArgumentOutOfRangeException()
    {
        var service = CreateService();


        Assert.Throws<ArgumentOutOfRangeException>(() => service.GenerateJwtToken(-1, "alice", "admin"));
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


        Assert.Throws<ArgumentOutOfRangeException>(() => service.GenerateJwtToken(42, "alice", "admin"));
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


        Assert.Throws<ArgumentNullException>(() => service.GenerateJwtToken(42, "alice", "admin"));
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


        Assert.Throws<ArgumentException>(() => service.GenerateJwtToken(42, "alice", "admin"));
    }


    // White-box tests
    [Fact]
    public void GenerateJwtToken_UsesHmacSha256()
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice", "admin");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);


        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Header.Alg);
    }


    [Fact]
    public void GenerateJwtToken_UsesExpectedClaimTypes()
    {
        var service = CreateService();


        var token = service.GenerateJwtToken(42, "alice", "admin");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);


        Assert.Contains(jwt.Claims, claim =>
            claim.Type == JwtRegisteredClaimNames.Sub && claim.Value == "42");
        Assert.Contains(jwt.Claims, claim =>
            claim.Type == ClaimTypes.Name && claim.Value == "alice");
        Assert.Contains(jwt.Claims, claim =>
            claim.Type == "role" && claim.Value == "admin");
        Assert.Contains(jwt.Claims, claim =>
            claim.Type == JwtRegisteredClaimNames.Jti && Guid.TryParse(claim.Value, out _));
    }


    [Fact]
    public void GenerateJwtToken_UsesConfiguredUtf8SigningKey()
    {
        var service = CreateService();
        var token = service.GenerateJwtToken(42, "alice", "admin");
        var handler = new JwtSecurityTokenHandler();
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey.Value)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false
        };


        var principal = handler.ValidateToken(token, validationParameters, out _);


        Assert.NotNull(principal.Identity);
        Assert.True(principal.Identity.IsAuthenticated);
    }


    private static JwtService CreateService() =>
        new(Options.Create(new JwtOptions
        {
            Key = SigningKey.Value,
            Issuer = Issuer,
            Audience = Audience,
            ExpirationMinutes = ExpirationMinutes
        }));


    private static string LoadSigningKey()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(JwtServiceTests).Assembly, optional: true)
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

