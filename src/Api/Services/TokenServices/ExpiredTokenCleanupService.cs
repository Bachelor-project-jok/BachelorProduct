using BachelorProduct.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Services.TokenServices
{
    public class ExpiredTokenCleanupService :BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ExpiredTokenCleanupService> _logger;

        public ExpiredTokenCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<ExpiredTokenCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    var deleted = await db.RevokedTokens
                        .Where(token => token.ExpiresAt <= DateTime.UtcNow)
                        .ExecuteDeleteAsync(cancellationToken);

                    if (deleted > 0)
                    {
                        _logger.LogInformation(
                            "Removed {Count} expired revoked tokens",
                            deleted);
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Error cleaning up expired tokens");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromHours(1), cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
