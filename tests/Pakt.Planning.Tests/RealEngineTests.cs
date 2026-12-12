using System.Diagnostics;

using Pakt.Engine;

using Xunit.Abstractions;

namespace Pakt.Planning.Tests;

/// <summary>The planner on the engine's own <see cref="Packer"/>: the hand-checked cases must hold there too.</summary>
public class RealEngineTests(ITestOutputHelper output)
{
    private static readonly CarrierRule Rule = new("test", "Test", 3000, DesiRounding.UpToWhole);

    private static BoxType Box(string id, int l, int w, int h) => new(id, id, new Size(l, w, h), new Size(l, w, h));

    private static HistoricalOrder Order(string id, int l, int w, int h, int grams = 100) =>
        new(id, [new Item("p", "p", new Size(l, w, h), grams)]);

    [Theory]
    [InlineData(1, "C", 36)]
    [InlineData(2, "B,C", 18)]
    [InlineData(3, "B,C,D", 16)]
    public void Hand_checked_sets_hold_with_the_engine(int k, string boxes, int total)
    {
        BoxType[] candidates = [Box("A", 100, 100, 100), Box("B", 200, 200, 200), Box("C", 300, 300, 300), Box("D", 200, 200, 100)];
        HistoricalOrder[] orders =
            [Order("o1", 90, 90, 90, grams: 1500), Order("o2", 190, 190, 90), Order("o3", 190, 190, 190), Order("o4", 290, 290, 100)];

        var plan = new BoxSetPlanner(new Packer()).Plan(new BoxSetPlanRequest(orders, candidates, k, Rule));

        Assert.Equal(boxes, string.Join(',', plan.Recommended.Boxes.Select(b => b.Id)));
        Assert.Equal(total, plan.Recommended.TotalChargeableWeight);
    }

    [Fact]
    public void Thousand_orders_and_thirty_candidates_serial_and_parallel()
    {
        var orders = BoxSetPlannerTests.RandomOrders(1000, seed: 42);
        var candidates = CandidateGrid.Generate(orders);

        // Warm up the JIT so the first timed run is not charged for it.
        new BoxSetPlanner(new Packer()).Plan(new BoxSetPlanRequest(orders[..50], candidates, 4, Rule));

        var serial = Timed(new BoxSetPlanner(new Packer()), orders, candidates, "serial");
        var parallel = Timed(new BoxSetPlanner(new Packer(), new PlannerOptions(Environment.ProcessorCount)), orders, candidates, $"parallel ({Environment.ProcessorCount})");

        Assert.Equal(serial.Recommended.Boxes, parallel.Recommended.Boxes);
        Assert.Equal(serial.Recommended.TotalChargeableWeight, parallel.Recommended.TotalChargeableWeight);
    }

    private BoxSetPlan Timed(BoxSetPlanner planner, HistoricalOrder[] orders, IReadOnlyList<BoxType> candidates, string label)
    {
        var stopwatch = Stopwatch.StartNew();
        var plan = planner.Plan(new BoxSetPlanRequest(orders, candidates, 4, Rule));
        stopwatch.Stop();
        output.WriteLine($"{label}: 1000 orders × {candidates.Count} candidates, k = 4: {stopwatch.ElapsedMilliseconds} ms; " +
            $"{plan.Stats.PackCalls} pack calls, {plan.Stats.SkippedImpossible} skipped, {plan.Stats.ReusedDuplicates} reused; " +
            $"total {plan.Recommended.TotalChargeableWeight}, unfit {plan.Recommended.UnfitOrderIds.Count}");
        return plan;
    }
}
