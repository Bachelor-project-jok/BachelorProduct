using System.Globalization;
using System.Reflection;
using BachelorProduct.Benchmarks.Models;
using System.Text;

namespace BachelorProduct.Benchmarks.Reporting;

public static class CsvReporter
{
    public static async Task WriteAsync(string path, IEnumerable<BenchmarkResult> results)
    {
        var properties = typeof(BenchmarkResult).GetProperties(BindingFlags.Instance | BindingFlags.Public);
        await using var writer = new StreamWriter(path, false, new System.Text.UTF8Encoding(true));
        await writer.WriteLineAsync(string.Join(',', properties.Select(p => p.Name)));
        foreach (var result in results)
            await writer.WriteLineAsync(string.Join(',', properties.Select(p => Convert.ToString(p.GetValue(result), CultureInfo.InvariantCulture))));
    }

    public static async Task WriteLatencySamplesAsync(string path, IEnumerable<LatencySample> samples)
    {
        var properties = typeof(LatencySample).GetProperties(BindingFlags.Instance | BindingFlags.Public);
        await using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
        await writer.WriteLineAsync(string.Join(',', properties.Select(p => p.Name)));
        foreach (var sample in samples)
            await writer.WriteLineAsync(string.Join(',', properties.Select(p => Convert.ToString(p.GetValue(sample), CultureInfo.InvariantCulture))));
    }
}
