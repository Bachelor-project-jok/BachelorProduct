using BachelorProduct.Api.Repositories;
using System.Diagnostics;
using System.Net.WebSockets;

namespace BachelorProduct.Api.Services
{
    public class WorkerHost : IHostedService
    {
        private readonly IConfiguration _configuration;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IWorkerClient _workerClient;
        private Process? workerProcess;

        public WorkerHost(IConfiguration configuration, IServiceScopeFactory scopeFactory, IWorkerClient workerClient)
        {
            _configuration = configuration;
            _scopeFactory = scopeFactory;
            _workerClient = workerClient;
        }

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
            var workerTransport = _configuration["Worker:Transport"];

            if (await TryConnectAsync(cancellationToken))
            {
                Console.WriteLine($"Connected to existing worker using {workerTransport}.");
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

            workerStartInfo.ArgumentList.Add($"--Worker:ApiProcessId={Environment.ProcessId}");

            workerProcess = Process.Start(workerStartInfo);

            if (workerProcess is null)
            {
                throw new InvalidOperationException("Could not start worker.exe");
            }

            AppDomain.CurrentDomain.ProcessExit += OnApiProcessExit;

            while (!workerProcess.HasExited)
            {
                if (await TryConnectAsync(cancellationToken))
                {
                    Console.WriteLine($"Started and connected to worker using {workerTransport}.");
                    return;
                }

                await Task.Delay(100, cancellationToken);
            }

            var error = await workerProcess.StandardError.ReadToEndAsync(cancellationToken);
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(error)
                    ? $"Worker exited before it could be reached using {workerTransport}."
                    : $"Worker exited before starting: {error}");
        }

        private async Task<bool> TryConnectAsync(CancellationToken cancellationToken)
        {
            try
            {
                var startupCars = await _workerClient.GetCarsAsync(cancellationToken);
                var startupUsers = await _workerClient.GetUsersAsync(cancellationToken);

                Console.WriteLine($"Worker returned {startupCars.Cars.Count} cars during startup.");
                Console.WriteLine($"Worker returned {startupUsers.Users.Count} users during startup.");

                using var scope = _scopeFactory.CreateScope();
                var carRepository = scope.ServiceProvider.GetRequiredService<CarRepository>();
                await carRepository.SaveCarsAsync(startupCars.Cars, cancellationToken);

                var userRepository = scope.ServiceProvider.GetRequiredService<UserRepository>();
                await userRepository.SaveUsersAsync(startupUsers.Users, cancellationToken);
                return true;
            }
            catch (Exception exception) when (
                exception is Grpc.Core.RpcException
                    or HttpRequestException
                    or WebSocketException
                    or TimeoutException
                    or IOException
                    or OperationCanceledException)
            {
                return false;
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            AppDomain.CurrentDomain.ProcessExit -= OnApiProcessExit;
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
