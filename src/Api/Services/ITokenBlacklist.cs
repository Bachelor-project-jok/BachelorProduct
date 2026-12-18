namespace BachelorProduct.Api.Services
{
    public interface ITokenBlacklist
    {
        Task<bool> IsRevokedAsync(string jti);
        Task RevokeAsync(string jti, DateTime expiresAt);
        Task<List<string>> DebugGetAllTokens();
    }
}