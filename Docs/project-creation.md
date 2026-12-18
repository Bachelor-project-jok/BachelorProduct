

```powershell
dotnet new webapi --name BachelorProduct.Api --output ".\src\Api" -f net10.0 --use-controllers --no-restore
 dotnet add ".\src\Api\BachelorProduct.Api.csproj" package Grpc.Net.ClientFactory --version 2.64.0 --no-restore
 dotnet add ".\src\Api\BachelorProduct.Api.csproj" package Microsoft.AspNetCore.OpenApi --version 10.0.15 --no-restore
 dotnet add ".\src\Api\BachelorProduct.Api.csproj" package Swashbuckle.AspNetCore.SwaggerUI --version 10.1.7 --no-restore
dotnet restore .\src\Api\BachelorProduct.Api.csproj
```


``````powershell
dotnet new classlib -n BachelorProduct.Contracts -o src/Contracts -f net10.0 --no-restore
dotnet new grpc -n BachelorProduct.Worker -o src/Worker -f net10.0 --no-restore
dotnet restore .\src\Worker\BachelorProduct.Worker.csproj
```


```powershell
 dotnet add ".\src\Worker\BachelorProduct.Worker.csproj" package Grpc.AspNetCore.Server.Reflection --no-restore
```

```powershell
dotnet add src/Contracts/BachelorProduct.Contracts.csproj package Google.Protobuf --no-restore
dotnet add src/Contracts/BachelorProduct.Contracts.csproj package Grpc.Tools --no-restore
dotnet add src/Contracts/BachelorProduct.Contracts.csproj package Grpc.Core.Api --no-restore
dotnet restore .\src\Contracts\BachelorProduct.Contracts.csproj
```

```powershell
dotnet new sln --name BachelorProduct.Worker --format slnx --output solutions
dotnet new sln --name BachelorProduct.Full --format slnx --output solutions
```

```powershell
dotnet sln solutions/BachelorProduct.Worker.slnx add .\src\Worker\BachelorProduct.Worker.csproj
dotnet sln solutions/BachelorProduct.Worker.slnx add .\src\Contracts\BachelorProduct.Contracts.csproj
dotnet sln solutions/BachelorProduct.Full.slnx add .\src\Api\BachelorProduct.Api.csproj
dotnet sln solutions/BachelorProduct.Full.slnx add .\src\Contracts\BachelorProduct.Contracts.csproj
dotnet sln solutions/BachelorProduct.Full.slnx add .\src\Worker\BachelorProduct.Worker.csproj
```

```powershell
dotnet add .\src\Worker\BachelorProduct.Worker.csproj reference .\src\Contracts\BachelorProduct.Contracts.cspro,
dotnet add .\src\Api\BachelorProduct.Api.csproj reference .\src\Contracts\BachelorProduct.Contracts.csproj

```


After openening repo for the first time or installing new nuget packages:


```powershell
dotnet restore .\src\Contracts\BachelorProduct.Contracts.csproj
dotnet restore .\src\Api\BachelorProduct.Api.csproj
dotnet restore .\src\Worker\BachelorProduct.Worker.csproj
dotnet build .\src\Contracts\BachelorProduct.Contracts.csproj   
dotnet build .\src\Worker\BachelorProduct.Worker.csproj   
dotnet build .\src\Api\BachelorProduct.Api.csproj   
```