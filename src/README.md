# Database setup (SQLite + EF Core)

Run all commands from the **repository root**, not from `src`.

SQLite needs no server and no separate installation. The database is a local file, so each person has their own data.


Install first:

- .NET 10 SDK (x64)
- ASP.NET Core Runtime 10 (x86), needed to run the Worker

Then run:

```powershell
# Run this after cloning: installs dotnet-ef at the version the repo uses
dotnet tool restore

dotnet build .\src\Api\BachelorProduct.Api.csproj
dotnet build .\src\Worker\BachelorProduct.Worker.csproj

# Creates or updates your local database. Only works once the repo has a migration.
dotnet ef database update --project .\src\Api
```

Run `dotnet ef database update` again whenever someone adds a new migration.

The same command adds test data to empty tables: 400 cars and the users `kader`, `olivia` and `jeppe`, all with the password `password123`.

## How it was set up (already done, do not run again)

```powershell
# Packages
dotnet add .\src\Api\BachelorProduct.Api.csproj package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.16
dotnet add .\src\Api\BachelorProduct.Api.csproj package Microsoft.EntityFrameworkCore.Design --version 10.0.16

# Migration tool
dotnet new tool-manifest
dotnet tool install dotnet-ef --version 10.0.16

# Check that EF Core finds the database context
dotnet ef dbcontext info --project .\src\Api
```

## Changing the database

After changing the database classes:

```powershell
# Replace <MigrationName> with a short description, for example InitialCreate
dotnet ef migrations add <MigrationName> --project .\src\Api
dotnet ef database update --project .\src\Api
```

Commit the migration files. Do not commit the `.db` file.
