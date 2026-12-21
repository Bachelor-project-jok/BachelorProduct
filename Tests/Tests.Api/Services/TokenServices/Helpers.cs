using BachelorProduct.Api.Data;
using BachelorProduct.Api.Services.TokenServices;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;


namespace Tests.Api.Services.TokenServices;


internal static class JwtServiceTestHelpers
{
    internal static readonly string SigningKey = LoadSigningKey();
    internal const string Issuer = "test-issuer";
    internal const string Audience = "test-audience";
    internal const int ExpirationMinutes = 60;


    internal static JwtService CreateService()
    {
        return new JwtService(Options.Create(new JwtOptions
        {
            Key = SigningKey,
            Issuer = Issuer,
            Audience = Audience,
            ExpirationMinutes = ExpirationMinutes
        }));
    }


    /// <summary>
    /// Loads the JWT signing key from local user secrets or the
    /// <c>Jwt__Key</c> environment variable.
    /// </summary>
    /// <remarks>
    /// The assembly-based user-secrets overload is used because this helper is
    /// a static class and therefore cannot be used as the generic type
    /// argument of <c>AddUserSecrets&lt;T&gt;</c>. The test assembly contains
    /// the <c>UserSecretsId</c>, so this loads the same secrets as the
    /// original generic call. In CI, user secrets are normally unavailable,
    /// so the environment-variable fallback must provide a key of at least
    /// 32 characters.
    /// </remarks>
    private static string LoadSigningKey()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(JwtServiceTestHelpers).Assembly, optional: true)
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

