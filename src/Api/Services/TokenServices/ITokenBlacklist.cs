namespace BachelorProduct.Api.Services.TokenServices
{
    public interface ITokenBlacklist
    {
        Task<bool> IsRevokedAsync(string jti);
        Task RevokeAsync(string jti, DateTime expiresAt);
        Task<List<string>> DebugGetAllTokens();
    }
}