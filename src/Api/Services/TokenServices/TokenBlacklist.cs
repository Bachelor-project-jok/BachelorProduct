using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.Models;
using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Services.TokenServices
{
    public class TokenBlacklist(AppDbContext dbContext) : ITokenBlacklist
    {
        public async Task RevokeAsync(string jti, DateTime expiresAt)
        {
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

        public async Task<bool> IsRevokedAsync(string jti)
        {
            return await dbContext.RevokedTokens
                .AnyAsync(token => token.Id == jti && token.ExpiresAt > DateTime.UtcNow);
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
