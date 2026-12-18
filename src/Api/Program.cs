using BachelorProduct.Api.Data;
using BachelorProduct.Api.Services;
using BachelorProduct.Contracts.NamedPipes;
using Microsoft.EntityFrameworkCore;
using WorkerRpcClient = BachelorProduct.Contracts.V1.Worker.WorkerClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var workerGrpcAddress = builder.Configuration["Worker:GrpcAddress"]
    ?? "http://127.0.0.1:5005";
builder.Services.AddGrpcClient<WorkerRpcClient>(options =>
{
    options.Address = new Uri(workerGrpcAddress);
});
builder.Services.AddSingleton(new NamedPipeWorkerClient(
    builder.Configuration["Worker:NamedPipeName"] ?? "bachelorproduct-worker"));


builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default"))
        // Runs on "dotnet ef database update"
        .UseSeeding((context, _) => SeedData.Seed((AppDbContext)context)));

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSingleton<WorkerHost>();
builder.Services.AddHostedService(
    services => services.GetRequiredService<WorkerHost>());
builder.Services.AddSingleton<IWorkerClient, NamedPipeWorkerClient>();
//builder.Services.AddSingleton<IWorkerClient, WorkerGrpcClient>();




var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "BachelorProduct API");
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();