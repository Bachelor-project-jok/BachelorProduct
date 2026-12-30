For running tests in visual studio IDE run in powwershell:
dotnet run --project .\src\Api\BachelorProduct.Api.csproj


If api is running ON HTTP in visual studio run:
dotnet test Tests\Tests.Api\Tests.Api.csproj --configuration Debug --no-restore -p:BuildProjectReferences=false --filter 'FullyQualifiedName~Tests.Api.ApiIntegrationTests.' --verbosity minimal;
