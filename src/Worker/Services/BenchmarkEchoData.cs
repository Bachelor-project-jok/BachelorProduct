using BachelorProduct.Contracts.Models;

namespace BachelorProduct.Worker.Services;

internal static class BenchmarkEchoData
{
    public static IReadOnlyList<CarModel> Cars { get; } =
    [
        new() { Id = 101, Manufacturer = "Benchmark Motors", Name = "Compact", Price = 24500, Year = 2025 },
        new() { Id = 102, Manufacturer = "Benchmark Motors", Name = "Touring", Price = 38750, Year = 2026 },
        new() { Id = 103, Manufacturer = "Northstar", Name = "Electric", Price = 51200, Year = 2025 }
    ];

    public static bool Enabled(IConfiguration configuration) =>
        configuration.GetValue<bool>("Worker:BenchmarkingEnabled");
}
