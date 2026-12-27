using BachelorProduct.Api.Data;
using BachelorProduct.Api.Repositories;
using BachelorProduct.Api.Services;
using BachelorProduct.Api.Services.TokenServices;
using Ganss.Xss;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using WorkerRpcClient = BachelorProduct.Contracts.V1.Worker.WorkerClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services
    .AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .Validate(options => !string.IsNullOrWhiteSpace(options.Key) && options.Key.Length >= 32,
        "Jwt:Key must be at least 32 characters long.")
    .ValidateOnStart();
builder.Services.AddSingleton<JwtService>();
var jwtOptions = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>()
    ?? throw new InvalidOperationException("The Jwt configuration section is required.");
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Tell Asp.NET not to rename claims
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = "role"
        };
        // Reject tokens that were revoked by logging out
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var jti = context.Principal?.FindFirst("jti")?.Value;
                var blacklist = context.HttpContext.RequestServices
                    .GetRequiredService<ITokenBlacklist>();

                if (jti is null || await blacklist.IsRevokedAsync(jti))
                {
                    context.Fail("Token has been revoked.");
                }
            }
        };
    });

var workerGrpcAddress = builder.Configuration["Worker:GrpcAddress"]
    ?? "http://127.0.0.1:5005";
builder.Services.AddGrpcClient<WorkerRpcClient>(options =>
{
    options.Address = new Uri(workerGrpcAddress);
});
builder.Services.AddSingleton<NamedPipeWorkerClient>();

//AddDbContext registers AppDbContext as scoped by default - one instance per HTTP request
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
//Background service has no request, so it has to create its own scope
builder.Services.AddHostedService<ExpiredTokenCleanupService>();
// Because it uses DBcontext it must be scoped
builder.Services.AddScoped<ITokenBlacklist, TokenBlacklist>();
builder.Services.AddScoped<IHtmlSanitizer, HtmlSanitizer>();


builder.Services.AddScoped<CarRepository>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<WishlistRepository>();
builder.Services.AddScoped<CarService>();
builder.Services.AddScoped<WishlistService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter the JWT token. Swagger will send it as a Bearer token.",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };

    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, securityScheme);
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(
            JwtBearerDefaults.AuthenticationScheme,
            document,
            null)] = []
    });
});

builder.Services.AddSingleton<WorkerHost>();
builder.Services.AddHostedService(
    services => services.GetRequiredService<WorkerHost>());

// Worker:Transport in appsettings.json decides how the API talks to the worker
var workerTransport = builder.Configuration["Worker:Transport"];
switch (workerTransport)
{
    case "gRPC":
        builder.Services.AddSingleton<IWorkerClient>(services =>
            new WorkerGrpcClient(services.GetRequiredService<WorkerRpcClient>()));
        break;
    case "NamedPipes":
        builder.Services.AddSingleton<IWorkerClient, NamedPipeWorkerClient>();
        break;
    case "WebSockets":
        builder.Services.AddSingleton<IWorkerClient, WebSocketWorkerClient>();
        break;
    default:
        throw new InvalidOperationException(
            $"Unknown Worker:Transport '{workerTransport}'. Use gRPC, NamedPipes or WebSockets.");
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    SeedData.SeedCars(db);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "BachelorProduct API");
    });
}

//Add headers to response for XSS prevention
app.Use(async (context, next) =>
{
    context.Response.Headers.Append(
        "Content-Security-Policy",
        "default-src 'none'; frame-ancestors 'none'; base-uri 'none';"
    );
    await next();

});

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
