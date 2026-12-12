using System.Diagnostics;
using Xunit.Abstractions;

namespace Pakt.Engine.Tests;

public class PerformanceTests(ITestOutputHelper output)
{
    public static TheoryData<string> Cases => new() { "50 units x 10 box types", "5 units x 1 box type" };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Packs_quickly(string name)
    {
        var request = name.StartsWith("50", StringComparison.Ordinal) ? Scenarios.FiftyUnitsTenBoxes() : Scenarios.FiveUnitsOneBox();
        var packer = new Packer();
        for (var i = 0; i < 50; i++)
        {
            packer.Pack(request); // let the JIT settle
        }

        const int runs = 200;
        PackResult result = null!;
        var timer = Stopwatch.StartNew();
        for (var i = 0; i < runs; i++)
        {
            result = packer.Pack(request);
        }

        var perRun = timer.Elapsed.TotalMilliseconds / runs;
        output.WriteLine($"{name}: {perRun:F3} ms per pack; {result.Boxes.Count} boxes, {result.TotalChargeableWeight} chargeable");
        Invariants.Check(request, result);
        Assert.Empty(result.Unplaced);

        // A loose guard against regressions on a CI machine; the browser target (300 ms) is measured by hand.
        Assert.True(perRun < 500, $"{perRun:F1} ms per pack");
    }

    [Fact]
    public void One_packer_serves_parallel_callers()
    {
        var packer = new Packer();
        var request = Scenarios.FiftyUnitsTenBoxes();
        var expected = System.Text.Json.JsonSerializer.Serialize(packer.Pack(request));

        var results = new string[32];
        Parallel.For(0, results.Length, i => results[i] = System.Text.Json.JsonSerializer.Serialize(packer.Pack(request)));

        Assert.All(results, r => Assert.Equal(expected, r));
    }
}
