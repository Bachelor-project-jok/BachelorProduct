using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BachelorProduct.Api.Services.TokenServices
{
    public sealed class JwtOptions
    {
        public const string SectionName = "Jwt";


        public required string Key { get; init; }
        public required string Issuer { get; init; }
        public required string Audience { get; init; }
        public int ExpirationMinutes { get; init; } = 60;
    }

    public sealed class JwtService(IOptions<JwtOptions> options)
    {
        private readonly JwtOptions _options = options.Value;


        public string GenerateJwtToken(int userId, string username, bool isAdmin = false)
        {
            if (userId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(userId),
                    userId,
                    "User ID must be greater than zero.");
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(username);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(ClaimTypes.Name, username)
            };

            if (isAdmin)
            {
                claims.Add(new Claim("role", "Admin"));
            }

            var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_options.Key));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes),
                signingCredentials: credentials);


            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
