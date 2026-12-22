using BachelorProduct.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;


namespace Tests.Api.Services.TokenServices;


internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;


    private TestDatabase(SqliteConnection connection, AppDbContext context)
    {
        _connection = connection;
        Context = context;
    }


    internal AppDbContext Context { get; }


    internal static async Task<TestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return new TestDatabase(connection, context);
    }


    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

