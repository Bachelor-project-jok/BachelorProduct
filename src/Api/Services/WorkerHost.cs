using BachelorProduct.Api.Repositories;
using BachelorProduct.Contracts.V1;
using Grpc.Net.Client;
using System.Diagnostics;

namespace BachelorProduct.Api.Services
{
    public class WorkerHost : IHostedService
    {
        private readonly IConfiguration _configuration;
        private readonly IServiceScopeFactory _scopeFactory;
        private Process? workerProcess;
        private GrpcChannel? channel;
        private Worker.WorkerClient? client;

        public WorkerHost(IConfiguration configuration, IServiceScopeFactory scopeFactory)
        {
            _configuration = configuration;
            _scopeFactory = scopeFactory;
        }

        public Worker.WorkerClient Client =>
            client ?? throw new InvalidOperationException("The worker has not started yet.");

        static string FindRepoRoot(string startDirectory)
        {
            var dir = new DirectoryInfo(startDirectory);
            while (dir is not null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, ".git")) ||
                    Directory.GetFiles(dir.FullName, "*.sln").Length > 0 ||
                    Directory.GetFiles(dir.FullName, "*.slnx").Length > 0 ||
                    (Directory.Exists(Path.Combine(dir.FullName, "src")) &&
                     Directory.Exists(Path.Combine(dir.FullName, "solutions"))))
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }

            throw new DirectoryNotFoundException($"Could not find repository root starting from '{startDirectory}'.");
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var workerAddress = _configuration["Worker:GrpcAddress"] ?? "http://127.0.0.1:5005";

            if (await TryConnectAsync(workerAddress, cancellationToken))
            {
                Console.WriteLine($"Connected to existing worker at {workerAddress}.");
                return;
            }

            var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
            var workerPath = Path.Combine(
                repoRoot,
                "src",
                "Worker",
                "bin",
                "Debug",
                "net10.0",
                "BachelorProduct.Worker.exe");

            var workerStartInfo = new ProcessStartInfo
            {
                FileName = workerPath,
                WorkingDirectory = Path.GetDirectoryName(workerPath)!,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            const string x86DotNetRoot = @"C:\Program Files (x86)\dotnet";
            var dotNetRootX86 = Directory.Exists(x86DotNetRoot)
                ? x86DotNetRoot
                : Environment.GetEnvironmentVariable("DOTNET_ROOT_X86");
            if (!string.IsNullOrWhiteSpace(dotNetRootX86))
            {
                workerStartInfo.Environment["DOTNET_ROOT"] = dotNetRootX86;
                workerStartInfo.Environment["DOTNET_ROOT_X86"] = dotNetRootX86;
            }

            workerProcess = Process.Start(workerStartInfo);

            if (workerProcess is null)
            {
                throw new InvalidOperationException("Could not start worker.exe");
            }

            AppDomain.CurrentDomain.ProcessExit += OnApiProcessExit;

            while (!workerProcess.HasExited)
            {
                if (await TryConnectAsync(workerAddress, cancellationToken))
                {
                    Console.WriteLine($"Started and connected to worker at {workerAddress}.");
                    return;
                }

                await Task.Delay(100, cancellationToken);
            }

            var error = await workerProcess.StandardError.ReadToEndAsync(cancellationToken);
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(error)
                    ? "Worker exited before reporting a reachable gRPC address."
                    : $"Worker exited before starting: {error}");
        }

        private async Task<bool> TryConnectAsync(string workerAddress, CancellationToken cancellationToken)
        {
            try
            {
                var candidateChannel = GrpcChannel.ForAddress(workerAddress);
                var candidateClient = new Worker.WorkerClient(candidateChannel);
                var startupItems = await candidateClient.GetItemsAsync(
                    new EmptyRequest(),
                    cancellationToken: cancellationToken);

                var startupUsers = await candidateClient.GetUsersAsync(
                    new EmptyRequest(),
                    cancellationToken: cancellationToken);

                channel = candidateChannel;
                client = candidateClient;
                Console.WriteLine($"Worker returned {startupItems.Cars.Count} cars during startup.");
                Console.WriteLine($"Worker returned {startupUsers.Users.Count} users during startup.");

                using var scope = _scopeFactory.CreateScope();
                var carRepository = scope.ServiceProvider.GetRequiredService<CarRepository>();
                await carRepository.SaveCarsAsync(startupItems.Cars, cancellationToken);

                var userRepository = scope.ServiceProvider.GetRequiredService<UserRepository>();
                await userRepository.SaveUsersAsync(startupUsers.Users, cancellationToken);
                return true;
            }
            catch (Exception exception) when (
                exception is Grpc.Core.RpcException
                    or HttpRequestException
                    or IOException
                    or OperationCanceledException)
            {
                return false;
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            AppDomain.CurrentDomain.ProcessExit -= OnApiProcessExit;
            channel?.Dispose();
            if (workerProcess is not null && !workerProcess.HasExited)
            {
                workerProcess.Kill(entireProcessTree: true);
                await workerProcess.WaitForExitAsync(cancellationToken);
            }
            workerProcess?.Dispose();
        }

        private void OnApiProcessExit(object? sender, EventArgs e)
        {
            if (workerProcess is not null && !workerProcess.HasExited)
            {
                workerProcess.Kill(entireProcessTree: true);
            }
        }
    }
}
