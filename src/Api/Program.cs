using BachelorProduct.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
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