using BachelorProduct.Contracts.V1;
using Grpc.Net.Client;
using System.Diagnostics;




namespace BachelorProduct.Api.Services
{
    public class WorkerHost : IHostedService
    {
        private Process? workerProcess;
        private GrpcChannel? channel;
        private Worker.WorkerClient? client;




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
            var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
            var workerPath = Path.Combine(
                repoRoot,
                "src",
                "Worker",
                "bin",
                "Debug",
                "net10.0",
                "BachelorProduct.Worker.exe");




            workerProcess = Process.Start(new ProcessStartInfo




            {
                FileName = workerPath,
                WorkingDirectory = Path.GetDirectoryName(workerPath)!,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });
            if (workerProcess is null)
            {
                throw new InvalidOperationException("Could not start worker.exe");
            }
            AppDomain.CurrentDomain.ProcessExit += OnApiProcessExit;
            string? workerAddress = null;
            string? line;




            //Worker may write many lines before it is ready
            while ((line = await workerProcess.StandardOutput.ReadLineAsync(cancellationToken)) is not null)
            {
                if (line.StartsWith("Worker ready at", StringComparison.Ordinal))
                {
                    workerAddress = line["Worker ready at".Length..].Trim();
                    break;
                }
            }
            if (string.IsNullOrWhiteSpace(workerAddress))
            {
                throw new InvalidOperationException("Worker did not report gRPC address.");
            }
            channel = GrpcChannel.ForAddress(workerAddress);
            var workerClient = new Worker.WorkerClient(channel);
            var startupItems = await workerClient.GetItemsAsync(
                new EmptyRequest(),
                cancellationToken: cancellationToken);


            Console.WriteLine($"Worker returned {startupItems.Items.Count} items during startup.");
            client = workerClient;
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














