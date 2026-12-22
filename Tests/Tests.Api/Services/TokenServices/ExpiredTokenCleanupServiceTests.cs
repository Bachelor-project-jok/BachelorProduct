using BachelorProduct.Api.Data;
using BachelorProduct.Api.Services.TokenServices;
using BachelorProduct.Contracts.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;


namespace Tests.Api.Services.TokenServices;


public sealed class ExpiredTokenCleanupServiceTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);


    // Black-box: observe the rows left in the database.
    [Fact]
    public async Task FirstCleanup_RemovesExpiredTokensAndKeepsUnexpiredTokens()
    {
        await using var database = await TestDatabase.CreateAsync();
        var now = DateTime.UtcNow;
        database.Context.RevokedTokens.AddRange(
            new RevokedToken { Id = "expired-1", ExpiresAt = now.AddHours(-1) },
            new RevokedToken { Id = "expired-2", ExpiresAt = now.AddHours(-2) },
            new RevokedToken { Id = "unexpired", ExpiresAt = now.AddHours(1) });
        await database.Context.SaveChangesAsync();


        var connection = database.Context.Database.GetDbConnection();
        await using var services = new ServiceCollection()
            .AddDbContext<AppDbContext>(options => options.UseSqlite(connection))
            .BuildServiceProvider();


        var (level, exception) = await RunUntilFirstLogAsync(
            services.GetRequiredService<IServiceScopeFactory>());


        Assert.Null(exception);
        Assert.Equal(LogLevel.Information, level);
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var remainingIds = await context.RevokedTokens.Select(token => token.Id).ToListAsync();
        Assert.Equal(new[] { "unexpired" }, remainingIds);
    }


    // White-box: observe scope disposal and error logging.
    [Fact]
    public async Task WhenContextResolutionFails_DisposesTheScopeAndStopsPromptly()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var scope = new TrackingScope(services);
        var factory = new StubScopeFactory(() => scope);


        var (level, exception) = await RunUntilFirstLogAsync(factory);


        Assert.Equal(LogLevel.Error, level);
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(1, scope.DisposeCount);
    }


    [Fact]
    public async Task WhenScopeCreationFails_LogsTheOriginalExceptionAndStopsPromptly()
    {
        var failure = new InvalidOperationException("Scope creation failed.");
        var factory = new StubScopeFactory(() => throw failure);


        var (level, exception) = await RunUntilFirstLogAsync(factory);


        Assert.Equal(LogLevel.Error, level);
        Assert.Same(failure, exception);
    }


    private static async Task<(LogLevel Level, Exception? Exception)> RunUntilFirstLogAsync(
        IServiceScopeFactory scopeFactory)
    {
        var logger = new FirstLogSignal();
        using var worker = new ExpiredTokenCleanupService(scopeFactory, logger);
        try
        {
            await worker.StartAsync(CancellationToken.None).WaitAsync(Timeout);
            return await logger.FirstLog.Task.WaitAsync(Timeout);
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None).WaitAsync(Timeout);
            if (worker.ExecuteTask is { IsFaulted: true } execution)
            {
                await execution;
            }
        }
    }


    private sealed class FirstLogSignal : ILogger<ExpiredTokenCleanupService>
    {
        internal TaskCompletionSource<(LogLevel Level, Exception? Exception)> FirstLog { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);


        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;


        public bool IsEnabled(LogLevel logLevel) => true;


        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter) =>
            FirstLog.TrySetResult((logLevel, exception));
    }


    private sealed class StubScopeFactory(Func<IServiceScope> createScope) : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => createScope();
    }


    private sealed class TrackingScope(IServiceProvider serviceProvider) : IServiceScope
    {
        public IServiceProvider ServiceProvider { get; } = serviceProvider;
        public int DisposeCount { get; private set; }


        public void Dispose() => DisposeCount++;
    }
}
