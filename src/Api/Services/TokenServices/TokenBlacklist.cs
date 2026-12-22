using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.Models;
using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Services.TokenServices
{
    public class TokenBlacklist(AppDbContext dbContext) : ITokenBlacklist
    {
        /// <summary>
        /// Stores a token as revoked until its supplied expiration time.
        /// </summary>
        /// <remarks>
        /// An already-expired token is still stored, but it will not be
        /// considered actively revoked by <see cref="IsRevokedAsync"/>.
        /// JWT lifetime validation remains responsible for rejecting expired
        /// tokens during authentication.
        /// </remarks>
        public async Task RevokeAsync(string jti, DateTime expiresAt)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(jti);

            var revokedToken = await dbContext.RevokedTokens
                .SingleOrDefaultAsync(token => token.Id == jti);

            if (revokedToken is null)
            {
                dbContext.RevokedTokens.Add(new RevokedToken
                {
                    Id = jti,
                    ExpiresAt = expiresAt.ToUniversalTime()
                });
            }
            else
            {
                revokedToken.ExpiresAt = expiresAt.ToUniversalTime();
            }
            await dbContext.SaveChangesAsync();
        }


        /// <summary>
        /// Determines whether a token is currently listed as revoked.
        /// </summary>
        /// <remarks>
        /// A token is considered actively revoked only while its blacklist
        /// expiration is later than the UTC time captured before the query. Returning
        /// <see langword="false"/> for an expired entry does not authorize an
        /// expired JWT; JWT lifetime validation rejects expired tokens
        /// separately during authentication.
        /// </remarks>
        public async Task<bool> IsRevokedAsync(string jti)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(jti);

            var now = DateTime.UtcNow;
            return await dbContext.RevokedTokens
                .AnyAsync(token => token.Id == jti && token.ExpiresAt > now);
        }

        // use in this endpoint in authcontroller for debugging purposes only, not in production
        // [HttpGet("tokens")]
        // public async Task<IActionResult> GetAllTokens()
        // {
        //     return Ok(_tokenBlacklist.DebugGetAllTokens());
        // }
        public async Task<List<string>> DebugGetAllTokens()
        {
            return await dbContext.RevokedTokens
                .Select(token => token.Id)
                .ToListAsync();
        }
    }
}
