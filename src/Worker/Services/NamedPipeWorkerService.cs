using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using BachelorProduct.Contracts.NamedPipes;

namespace BachelorProduct.Worker.Services;

public sealed class NamedPipeWorkerService : BackgroundService
{
    public const string DefaultPipeName = "bachelorproduct-worker";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IFakedllService _fakedllService;
    private readonly ILogger<NamedPipeWorkerService> _logger;
    private readonly IConfiguration _configuration;
    private readonly string _pipeName;

    public NamedPipeWorkerService(
        IFakedllService fakedllService,
        ILogger<NamedPipeWorkerService> logger,
        IConfiguration configuration)
    {
        _fakedllService = fakedllService;
        _logger = logger;
        _configuration = configuration;
        _pipeName = configuration["Worker:NamedPipeName"] ?? DefaultPipeName;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Named-pipe worker listening on {PipeName}", _pipeName);

        while (!stoppingToken.IsCancellationRequested)
        {
            await using var pipe = new NamedPipeServerStream(
                _pipeName,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous);

            await pipe.WaitForConnectionAsync(stoppingToken);
            await HandleClientAsync(pipe, stoppingToken);
        }
    }

    private async Task HandleClientAsync(NamedPipeServerStream pipe, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
        await using var writer = new StreamWriter(pipe, new UTF8Encoding(false), leaveOpen: true);

        try
        {
            var json = await reader.ReadLineAsync(cancellationToken);
            if (json is null)
            {
                return;
            }

            var request = JsonSerializer.Deserialize<WorkerPipeRequest>(json, JsonOptions)
                ?? throw new InvalidDataException("The named-pipe request was empty.");
            var response = await DispatchAsync(request);
            await WriteResponseAsync(writer, response, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Named-pipe worker request failed");
            await WriteResponseAsync(writer, new WorkerPipeResponse
            {
                Success = false,
                Error = exception.Message
            }, cancellationToken);
        }
    }

    private async Task<WorkerPipeResponse> DispatchAsync(WorkerPipeRequest request)
    {
        switch (request.Operation)
        {
            case "GetCars":
            {
                var cars = await _fakedllService.GetAllCars();
                return new WorkerPipeResponse
                {
                    Success = true,
                    Cars = cars.Select(item => new WorkerPipeCar
                    {
                        Id = item.Id,
                        Manufacturer = item.Manufacturer,
                        Name = item.Name,
                        Price = item.Price,
                        Year = item.Year
                    }).ToList()
                };
            }
            case "GetUsers":
            {
                var users = await _fakedllService.GetAllUsers();
                return new WorkerPipeResponse
                {
                    Success = true,
                    Users = users.Select(user => new WorkerPipeUser
                    {
                        Id = user.Id,
                        Username = user.Username,
                        Email = user.Email
                    }).ToList()
                };
            }
            case "Login":
            {
                var authenticated = _fakedllService.Login(
                    request.Username,
                    request.Password,
                    out var userId,
                    out var email,
                    out var role);

                return new WorkerPipeResponse
                {
                    Success = true,
                    Authenticated = authenticated,
                    UserId = userId,
                    Email = email,
                    Role = role
                };
            }
            case "BenchmarkEcho" when BenchmarkEchoData.Enabled(_configuration):
                return new WorkerPipeResponse
                {
                    Success = true,
                    Cars = BenchmarkEchoData.Cars.Select(item => new WorkerPipeCar
                    {
                        Id = item.Id, Manufacturer = item.Manufacturer, Name = item.Name,
                        Price = item.Price, Year = item.Year
                    }).ToList()
                };
            default:
                throw new InvalidOperationException($"Unknown named-pipe operation '{request.Operation}'.");
        }
    }

    private static async Task WriteResponseAsync(
        StreamWriter writer,
        WorkerPipeResponse response,
        CancellationToken cancellationToken)
    {
        await writer.WriteLineAsync(JsonSerializer.Serialize(response, JsonOptions));
        await writer.FlushAsync(cancellationToken);
    }
}
