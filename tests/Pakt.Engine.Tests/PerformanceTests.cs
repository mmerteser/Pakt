using System.Diagnostics;
using Xunit.Abstractions;

namespace Pakt.Engine.Tests;

public class PerformanceTests(ITestOutputHelper output)
{
    [Fact]
    public void Fifty_units_and_ten_box_types_pack_quickly()
    {
        var request = Scenarios.FiftyUnitsTenBoxes();
        var packer = new Packer();
        packer.Pack(request); // warm up the JIT

        var timer = Stopwatch.StartNew();
        const int runs = 10;
        PackResult result = null!;
        for (var i = 0; i < runs; i++)
        {
            result = packer.Pack(request);
        }

        var perRun = timer.Elapsed.TotalMilliseconds / runs;
        output.WriteLine($"{perRun:F1} ms per pack; {result.Boxes.Count} boxes, {result.TotalChargeableWeight} chargeable, {result.Unplaced.Count} unplaced");
        Invariants.Check(request, result);
        Assert.Empty(result.Unplaced);

        // A loose guard against regressions on a CI machine; the browser target (300 ms) is measured by hand.
        Assert.True(perRun < 1000, $"{perRun:F1} ms per pack");
    }
}
