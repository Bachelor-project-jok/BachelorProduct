using System.Reflection;
using BachelorProduct.Benchmarks.Models;


namespace Tests.Benchmarks;


public class BenchmarkRunnerTests
{
    [Fact]
    public void Percentile_ReturnsCeilingRankedValue()
    {
        var values = Enumerable.Range(1, 100).Select(value => (double)value).ToArray();


        var result = InvokePercentile(values, 0.95);


        Assert.Equal(95, result);
    }


    [Fact]
    public void Percentile_ReturnsZeroForEmptyInput()
    {
        var result = InvokePercentile([], 0.95);


        Assert.Equal(0, result);
    }


    [Fact]
    public void Percentile_ReturnsMaximumValueAt100thPercentile()
    {
        var values = new[] { 12d, 24d, 36d, 48d };


        var result = InvokePercentile(values, 1.0);


        Assert.Equal(48, result);
    }


    private static double InvokePercentile(double[] sortedValues, double percentile)
    {
        var runnerType = typeof(BenchmarkConfiguration).Assembly.GetType(
            "BachelorProduct.Benchmarks.Benchmarks.BenchmarkRunner")!;
        var percentileMethod = runnerType.GetMethod(
            "Percentile",
            BindingFlags.Static | BindingFlags.NonPublic)!;


        return (double)percentileMethod.Invoke(null, [sortedValues, percentile])!;
    }
}


