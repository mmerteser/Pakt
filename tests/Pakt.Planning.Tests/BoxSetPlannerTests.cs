using System.Diagnostics;

using Pakt.Engine;
using Pakt.Testing;

using Xunit.Abstractions;

namespace Pakt.Planning.Tests;

/// <summary>
/// Known cases worked out by hand. Boxes have no walls (outer = inner) and the rule is divisor 3000, rounded up to a
/// whole number, so desi = ceil(L × W × H in cm / 3000) and every 100 g order weighs 1 kg after rounding.
/// </summary>
public class BoxSetPlannerTests(ITestOutputHelper output)
{
    private static readonly CarrierRule Rule = new("test", "Test", 3000, DesiRounding.UpToWhole);

    private static BoxType Box(string id, int l, int w, int h) => new(id, id, new Size(l, w, h), new Size(l, w, h));

    private static HistoricalOrder Order(string id, int l, int w, int h, int grams = 100) =>
        new(id, [new Item("p", "p", new Size(l, w, h), grams)]);

    // Desi: A 100³ → 0.33 → 1, B 200³ → 2.67 → 3, C 300³ → 9, D 200×200×100 → 1.33 → 2.
    private static readonly BoxType[] Nested =
        [Box("A", 100, 100, 100), Box("B", 200, 200, 200), Box("C", 300, 300, 300), Box("D", 200, 200, 100)];

    // Chargeable weight of each order in each box (– = does not fit):
    //            A   B   C   D
    //  o1 1.5 kg 2   3   9   2      90×90×90, 1500 g → 2 kg
    //  o2        –   3   9   2      190×190×90
    //  o3        –   3   9   –      190×190×190
    //  o4        –   –   9   –      290×290×100
    private static readonly HistoricalOrder[] NestedOrders =
    [
        Order("o1", 90, 90, 90, grams: 1500),
        Order("o2", 190, 190, 90),
        Order("o3", 190, 190, 190),
        Order("o4", 290, 290, 100),
    ];

    private static BoxSetPlan Plan(IReadOnlyList<HistoricalOrder> orders, IReadOnlyList<BoxType> candidates, int k, IReadOnlyList<BoxType>? current = null) =>
        new BoxSetPlanner(new ShelfPacker()).Plan(new BoxSetPlanRequest(orders, candidates, k, Rule, current));

    [Fact]
    public void One_size_must_hold_every_order_so_only_the_largest_will_do()
    {
        var plan = Plan(NestedOrders, Nested, 1);

        Assert.Equal(["C"], plan.Recommended.Boxes.Select(b => b.Id));
        Assert.Equal(36m, plan.Recommended.TotalChargeableWeight);
        Assert.Empty(plan.Recommended.UnfitOrderIds);
    }

    [Fact]
    public void Two_sizes_pair_the_largest_with_the_one_that_saves_most()
    {
        // C+A = 2+9+9+9 = 29, C+B = 3+3+3+9 = 18, C+D = 2+2+9+9 = 22.
        var plan = Plan(NestedOrders, Nested, 2);

        Assert.Equal(["B", "C"], plan.Recommended.Boxes.Select(b => b.Id));
        Assert.Equal(18m, plan.Recommended.TotalChargeableWeight);
    }

    [Fact]
    public void Three_sizes_add_the_flat_box_and_assign_each_order_to_its_cheapest()
    {
        // B+C+A = 2+3+3+9 = 17, B+C+D = 2+2+3+9 = 16.
        var plan = Plan(NestedOrders, Nested, 3);

        Assert.Equal(["B", "C", "D"], plan.Recommended.Boxes.Select(b => b.Id));
        Assert.Equal(16m, plan.Recommended.TotalChargeableWeight);
        Assert.Equal(
            [("o1", "D", 2m), ("o2", "D", 2m), ("o3", "B", 3m), ("o4", "C", 9m)],
            plan.Recommended.Assignments.Select(a => (a.OrderId, a.BoxTypeId!, a.ChargeableWeight)));
    }

    [Fact]
    public void Swap_step_fixes_a_greedy_start_that_is_not_optimal()
    {
        // X 400×100×100 (desi 2) holds only the long item, Y 200×200×100 (desi 2) only the square one,
        // Z 400×200×100 (desi 3) holds both. Greedy takes Z first (the only single size that ships everything),
        // then X: 2 + 3 = 5. Swapping Z for Y gives 2 + 2 = 4.
        BoxType[] candidates = [Box("X", 400, 100, 100), Box("Y", 200, 200, 100), Box("Z", 400, 200, 100)];
        HistoricalOrder[] orders = [Order("long", 390, 90, 90), Order("square", 190, 190, 90)];

        var plan = Plan(orders, candidates, 2);

        Assert.Equal(["X", "Y"], plan.Recommended.Boxes.Select(b => b.Id));
        Assert.Equal(4m, plan.Recommended.TotalChargeableWeight);
        Assert.Equal(1, plan.Stats.SwapsApplied);
    }

    [Fact]
    public void Savings_compare_only_orders_both_sets_can_ship()
    {
        // Current set: only D. o3 and o4 do not fit it, so the comparison covers o1 and o2: 2 + 2 against 2 + 2.
        var plan = Plan(NestedOrders, Nested, 3, current: [Box("D", 200, 200, 100)]);

        Assert.NotNull(plan.Current);
        Assert.Equal(["o3", "o4"], plan.Current.UnfitOrderIds);
        Assert.Equal(new Savings(2, 4m, 4m, 0m, 0m), plan.Savings);
    }

    [Fact]
    public void Savings_against_a_single_large_box()
    {
        // Everything in C costs 36; the recommended three sizes cost 16: 20 saved, 55.6 %.
        var plan = Plan(NestedOrders, Nested, 3, current: [Box("C", 300, 300, 300)]);

        Assert.Equal(new Savings(4, 36m, 16m, 20m, 55.6m), plan.Savings);
    }

    [Fact]
    public void Orders_that_fit_nowhere_are_reported_and_left_out_of_the_total()
    {
        HistoricalOrder[] orders = [.. NestedOrders, Order("huge", 1000, 1000, 1000)];

        var plan = Plan(orders, Nested, 2);

        Assert.Equal(["huge"], plan.Recommended.UnfitOrderIds);
        Assert.Equal(18m, plan.Recommended.TotalChargeableWeight);
        var huge = plan.Recommended.Assignments.Single(a => a.OrderId == "huge");
        Assert.Null(huge.BoxTypeId);
    }

    [Fact]
    public void Asking_for_more_sizes_than_candidates_keeps_them_all()
    {
        var plan = Plan(NestedOrders, Nested, 10);

        Assert.Equal(4, plan.Recommended.Boxes.Count);
        Assert.Equal(16m, plan.Recommended.TotalChargeableWeight);
    }

    [Fact]
    public void Several_boxes_of_one_size_count_as_one_assignment()
    {
        // Two 190³ cubes fit neither one B nor one C, so each size needs two boxes: B 3 + 3 = 6, C 9 + 9 = 18.
        HistoricalOrder[] orders = [new("pair", [new Item("cube", "cube", new Size(190, 190, 190), 100, Quantity: 2)])];

        var plan = Plan(orders, [Box("B", 200, 200, 200), Box("C", 300, 300, 300)], 1);

        var only = Assert.Single(plan.Recommended.Assignments);
        Assert.Equal(("B", 2, 6m), (only.BoxTypeId, only.BoxesUsed, only.ChargeableWeight));
    }

    [Fact]
    public void Plan_is_deterministic()
    {
        var orders = RandomOrders(300, seed: 7);
        var candidates = CandidateGrid.Generate(orders);

        var a = Plan(orders, candidates, 4);
        var b = Plan(orders, candidates, 4);

        Assert.Equal(a.Recommended.Boxes, b.Recommended.Boxes);
        Assert.Equal(a.Recommended.Assignments, b.Recommended.Assignments);
    }

    [Fact]
    public void Invalid_requests_are_rejected()
    {
        var planner = new BoxSetPlanner(new ShelfPacker());

        Assert.Throws<ArgumentException>(() => planner.Plan(new BoxSetPlanRequest([], Nested, 2, Rule)));
        Assert.Throws<ArgumentException>(() => planner.Plan(new BoxSetPlanRequest(NestedOrders, [], 2, Rule)));
        Assert.Throws<ArgumentOutOfRangeException>(() => planner.Plan(new BoxSetPlanRequest(NestedOrders, Nested, 0, Rule)));
    }

    [Fact]
    public void Thousand_orders_and_thirty_candidates()
    {
        var orders = RandomOrders(1000, seed: 42);
        var candidates = CandidateGrid.Generate(orders);
        var packer = new ShelfPacker();

        var stopwatch = Stopwatch.StartNew();
        var plan = new BoxSetPlanner(packer).Plan(new BoxSetPlanRequest(orders, candidates, 4, Rule));
        stopwatch.Stop();

        Assert.Equal(30, candidates.Count);
        Assert.Equal(packer.Calls, plan.Stats.PackCalls);
        Assert.Equal(30_000, plan.Stats.PackCalls + plan.Stats.SkippedImpossible + plan.Stats.ReusedDuplicates);
        Assert.Equal(4, plan.Recommended.Boxes.Count);
        output.WriteLine($"1000 orders × {candidates.Count} candidates, k = 4, shelf test packer: {stopwatch.ElapsedMilliseconds} ms, " +
            $"{plan.Stats.PackCalls} pack calls, {plan.Stats.SkippedImpossible} skipped, {plan.Stats.SwapsApplied} swaps");
    }

    [Fact]
    public void Boxes_a_unit_cannot_enter_are_ruled_out_without_the_packer()
    {
        // o4 (290 × 290 × 100) cannot enter A, B or D in any orientation; o3 (190³) cannot enter A or D; o2 not A.
        var packer = new ShelfPacker();

        var plan = new BoxSetPlanner(packer).Plan(new BoxSetPlanRequest(NestedOrders, Nested, 2, Rule));

        Assert.Equal((10, 6), (plan.Stats.PackCalls, plan.Stats.SkippedImpossible));
        Assert.Equal(10, packer.Calls);
        Assert.Equal(18m, plan.Recommended.TotalChargeableWeight);
    }

    [Fact]
    public void Upright_units_and_weight_limits_rule_boxes_out_too()
    {
        var bottle = new Item("bottle", "bottle", new Size(80, 80, 250), 900, Orientation: Orientation.KeepUpright);
        var lying = new BoxType("lying", "lying", new Size(300, 200, 100), new Size(300, 200, 100));
        var light = new BoxType("light", "light", new Size(300, 300, 300), new Size(300, 300, 300), TareWeightGrams: 200, MaxWeightGrams: 1000);
        var fine = new BoxType("fine", "fine", new Size(100, 100, 260), new Size(100, 100, 260));
        var one = new PackOptions();

        Assert.False(BoxSetPlanner.MayFitForTests(lying, [bottle], one));   // 250 mm tall, box is 100 mm
        Assert.False(BoxSetPlanner.MayFitForTests(light, [bottle], one));   // 200 g tare + 900 g > 1000 g
        Assert.True(BoxSetPlanner.MayFitForTests(fine, [bottle], one));
        Assert.True(BoxSetPlanner.MayFitForTests(fine, [bottle with { Quantity = 3 }], one));
        Assert.False(BoxSetPlanner.MayFitForTests(fine, [bottle with { Quantity = 3 }], new PackOptions(AllowMultipleBoxes: false)));
    }

    [Fact]
    public void Orders_with_the_same_contents_are_packed_once()
    {
        // Same sizes, weights and quantities under other order ids and product names: one row is copied.
        HistoricalOrder[] orders =
        [
            .. NestedOrders,
            new("o1-again", [new Item("other", "other", new Size(90, 90, 90), 1500)]),
        ];
        var packer = new ShelfPacker();

        var plan = new BoxSetPlanner(packer).Plan(new BoxSetPlanRequest(orders, Nested, 3, Rule));

        Assert.Equal((10, 4), (plan.Stats.PackCalls, plan.Stats.ReusedDuplicates));
        Assert.Equal(18m, plan.Recommended.TotalChargeableWeight);   // 16 + o1-again in D for 2
    }

    [Fact]
    public void Parallel_packing_gives_the_same_plan()
    {
        var orders = RandomOrders(400, seed: 11);
        var candidates = CandidateGrid.Generate(orders);
        var request = new BoxSetPlanRequest(orders, candidates, 4, Rule);

        var serial = new BoxSetPlanner(new ShelfPacker()).Plan(request);
        var parallel = new BoxSetPlanner(new ShelfPacker(), new PlannerOptions(MaxDegreeOfParallelism: 4)).Plan(request);

        Assert.Equal(serial.Recommended.Boxes, parallel.Recommended.Boxes);
        Assert.Equal(serial.Recommended.Assignments, parallel.Recommended.Assignments);
        Assert.Equal(serial.Stats.PackCalls, parallel.Stats.PackCalls);
    }

    /// <summary>Orders of one to four product lines with sizes from 20 to 400 mm, from a fixed seed.</summary>
    internal static HistoricalOrder[] RandomOrders(int count, int seed)
    {
        var random = new Random(seed);
        return Enumerable.Range(1, count).Select(i =>
        {
            var lines = random.Next(1, 5);
            var items = Enumerable.Range(1, lines).Select(n => new Item(
                $"p{n}",
                $"p{n}",
                new Size(random.Next(20, 401), random.Next(20, 301), random.Next(10, 201)),
                random.Next(50, 3001),
                random.Next(1, 4))).ToArray();
            return new HistoricalOrder($"{i}", items);
        }).ToArray();
    }
}
