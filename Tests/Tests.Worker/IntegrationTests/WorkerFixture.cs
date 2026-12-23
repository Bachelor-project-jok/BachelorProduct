using System.Diagnostics;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using BachelorProduct.Contracts.NamedPipes;


namespace Tests.Worker.IntegrationTests;


[CollectionDefinition("Worker integration", DisableParallelization = true)]
public sealed class WorkerIntegrationCollection : ICollectionFixture<WorkerFixture>
{
    public const string Name = "Worker integration";
}


public class WorkerFixture : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly StringBuilder _output = new();
    private readonly object _outputLock = new();
    private Process? _worker;


    public string GrpcAddress { get; private set; } = string.Empty;
    public string NamedPipeName { get; } = $"worker-test-{Guid.NewGuid():N}";
    public string WebSocketAddress { get; private set; } = string.Empty;


    public async Task InitializeAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var workerProject = Path.Combine(
            repositoryRoot, "src", "Worker", "BachelorProduct.Worker.csproj");


        GrpcAddress = $"http://127.0.0.1:{GetAvailablePort()}";
        WebSocketAddress = $"ws://127.0.0.1:{GetAvailablePort()}/worker-ws";


        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repositoryRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(workerProject);
        startInfo.ArgumentList.Add("--configuration");
        startInfo.ArgumentList.Add("Debug");
        startInfo.ArgumentList.Add("--no-build");
        startInfo.ArgumentList.Add("--no-launch-profile");
        startInfo.ArgumentList.Add("--arch");
        startInfo.ArgumentList.Add("x86");
        startInfo.Environment["Worker__GrpcAddress"] = GrpcAddress;
        startInfo.Environment["Worker__NamedPipeName"] = NamedPipeName;
        startInfo.Environment["Worker__WebSocketAddress"] = WebSocketAddress;
        ConfigureAdditionalEnvironment(startInfo.Environment);


        _worker = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start the Worker process.");
        _worker.OutputDataReceived += (_, args) => AppendOutput(args.Data);
        _worker.ErrorDataReceived += (_, args) => AppendOutput(args.Data);
        _worker.BeginOutputReadLine();
        _worker.BeginErrorReadLine();


        try
        {
            await WaitForGrpcListenerAsync();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }


    public async Task<WorkerPipeResponse> SendAsync(WorkerPipeRequest request)
    {
        if (_worker is null)
        {
            throw new InvalidOperationException("The Worker process has not been started.");
        }


        await using var pipe = await ConnectToNamedPipeAsync();
        using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
        await using var writer = new StreamWriter(
            pipe, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true);


        await writer.WriteLineAsync(JsonSerializer.Serialize(request, JsonOptions));
        await writer.FlushAsync();


        var responseJson = await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(10));
        if (responseJson is null)
        {
            throw new IOException(
                $"Worker closed the named pipe without a response.{Environment.NewLine}{GetOutput()}");
        }


        return JsonSerializer.Deserialize<WorkerPipeResponse>(responseJson, JsonOptions)
            ?? throw new InvalidDataException("Worker returned an empty named-pipe response.");
    }


    protected virtual void ConfigureAdditionalEnvironment(IDictionary<string, string?> environment)
    {
    }


    public async Task DisposeAsync()
    {
        if (_worker is null)
        {
            return;
        }


        if (!_worker.HasExited)
        {
            _worker.Kill(entireProcessTree: true);
            await _worker.WaitForExitAsync();
        }


        _worker.Dispose();
        _worker = null;
    }


    private async Task WaitForGrpcListenerAsync()
    {
        var address = new Uri(GrpcAddress);
        var timeout = TimeSpan.FromSeconds(30);
        var stopwatch = Stopwatch.StartNew();


        while (stopwatch.Elapsed < timeout)
        {
            if (_worker!.HasExited)
            {
                throw new InvalidOperationException(
                    $"Worker exited with code {_worker.ExitCode}.{Environment.NewLine}{GetOutput()}");
            }


            using var client = new TcpClient();
            try
            {
                await client.ConnectAsync(address.Host, address.Port);
                return;
            }
            catch (SocketException)
            {
                await Task.Delay(100);
            }
        }


        throw new TimeoutException(
            $"Worker did not start listening at {GrpcAddress}.{Environment.NewLine}{GetOutput()}");
    }


    private async Task<NamedPipeClientStream> ConnectToNamedPipeAsync()
    {
        var timeout = TimeSpan.FromSeconds(30);
        var stopwatch = Stopwatch.StartNew();


        while (stopwatch.Elapsed < timeout)
        {
            if (_worker!.HasExited)
            {
                throw new InvalidOperationException(
                    $"Worker exited with code {_worker.ExitCode}.{Environment.NewLine}{GetOutput()}");
            }


            var pipe = new NamedPipeClientStream(
                ".", NamedPipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                await pipe.ConnectAsync(500);
                return pipe;
            }
            catch (TimeoutException)
            {
                pipe.Dispose();
                await Task.Delay(100);
            }
        }


        throw new TimeoutException(
            $"Could not connect to Worker named pipe '{NamedPipeName}'.{Environment.NewLine}{GetOutput()}");
    }


    private void AppendOutput(string? line)
    {
        if (line is null)
        {
            return;
        }


        lock (_outputLock)
        {
            _output.AppendLine(line);
        }
    }


    private string GetOutput()
    {
        lock (_outputLock)
        {
            return _output.ToString();
        }
    }


    private static int GetAvailablePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }


    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(
                    directory.FullName, "src", "Worker", "BachelorProduct.Worker.csproj")))
            {
                return directory.FullName;
            }


            directory = directory.Parent;
        }


        throw new DirectoryNotFoundException(
            "Could not locate the repository root containing the Worker project.");
    }
}
