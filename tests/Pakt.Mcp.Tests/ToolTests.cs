using ModelContextProtocol;

using Pakt.Mcp.Tools;
using Pakt.Planning;
using Pakt.Testing;

namespace Pakt.Mcp.Tests;

/// <summary>
/// The tools called directly, with the shelf-packing test double. Desi rule: divisor 3000, rounded up to a whole number.
/// </summary>
public class ToolTests
{
    private readonly ShelfPacker _packer = new();

    private PackingTools Packing => new(_packer);

    private PlanningTools Planning => new(new BoxSetPlanner(_packer));

    private static BoxInput Box(string id, int l, int w, int h) => new()
    {
        Id = id,
        InnerLengthMm = l,
        InnerWidthMm = w,
        InnerHeightMm = h,
        OuterLengthMm = l,
        OuterWidthMm = w,
        OuterHeightMm = h,
    };

    private static ItemInput Item(int l, int w, int h, int grams = 100, int quantity = 1) =>
        new() { LengthMm = l, WidthMm = w, HeightMm = h, WeightG = grams, Quantity = quantity };

    // ---- calculate_desi --------------------------------------------------------------------------------------

    [Fact]
    public void Desi_decides_when_the_parcel_is_light_for_its_size()
    {
        // 40 × 30 × 25 cm = 30 000 cm³ / 3000 = 10 desi; 2.5 kg rounds up to 3.
        var result = DesiTools.CalculateDesi(400, 300, 250, 2500);

        Assert.Equal((10m, 3m, 10m, ChargedBy.Desi), (result.Desi, result.ActualKg, result.ChargeableWeight, result.ChargedBy));
        Assert.Equal("40 × 30 × 25 cm / 3000 = 10 → desi 10; 2500 g → 3 kg; chargeable = max(10, 3) = 10", result.Working);
    }

    [Fact]
    public void Weight_decides_when_the_parcel_is_heavy_for_its_size()
    {
        // 20 × 15 × 10 cm = 3000 cm³ → 1 desi; 4.2 kg → 5.
        var result = DesiTools.CalculateDesi(200, 150, 100, 4200);

        Assert.Equal((1m, 5m, 5m, ChargedBy.Weight), (result.Desi, result.ActualKg, result.ChargeableWeight, result.ChargedBy));
    }

    [Theory]
    [InlineData(5000, RoundingInput.UpToWhole, 6)]      // 30 000 / 5000 = 6
    [InlineData(3000, RoundingInput.UpToHalf, 10)]      // exactly 10
    [InlineData(4000, RoundingInput.UpToHalf, 7.5)]     // 7.5
    [InlineData(7000, RoundingInput.None, 4.29)]        // 4.2857 → 4.29
    [InlineData(7000, RoundingInput.UpToWhole, 5)]
    public void Divisor_and_rounding_are_the_callers_choice(int divisor, RoundingInput rounding, decimal expectedDesi)
    {
        Assert.Equal(expectedDesi, DesiTools.CalculateDesi(400, 300, 250, 100, divisor, rounding).Desi);
    }

    [Theory]
    [InlineData(-4, 300, 250, 2500, 3000, "lengthMm is -4 but must be a positive whole number of millimetres (cm × 10).")]
    [InlineData(400, 300, 25_000, 2500, 3000, "heightMm is 25000 mm (25 m), more than the 10000 mm limit. Was the value already in mm? Do not multiply twice.")]
    [InlineData(400, 300, 250, -1, 3000, "weightG is -1 but must be a non-negative whole number of grams (kg × 1000).")]
    [InlineData(400, 300, 250, 2500, 0, "divisor is 0 but must be a positive whole number such as 3000")]
    public void Bad_parcels_are_explained(int l, int w, int h, int g, int divisor, string expected)
    {
        var ex = Assert.Throws<McpException>(() => DesiTools.CalculateDesi(l, w, h, g, divisor));

        Assert.Contains(expected, ex.Message, StringComparison.Ordinal);
    }

    // ---- pack_order ------------------------------------------------------------------------------------------

    [Fact]
    public void Pack_order_takes_the_box_with_the_lowest_chargeable_weight()
    {
        // 190 × 190 × 90 fits both: the cube (200³, desi 3) and the flat box (200 × 200 × 100, desi 2).
        var result = Packing.PackOrder([Item(190, 190, 90)], [Box("cube", 200, 200, 200), Box("flat", 200, 200, 100)]);

        Assert.Equal(BoxSource.Given, result.BoxSource);
        Assert.Equal(2m, result.TotalChargeableWeight);
        var box = Assert.Single(result.Boxes);
        Assert.Equal("flat", box.BoxId);
        Assert.Equal("200×200×100 mm", box.Inner);
        Assert.Equal((2m, 1m, ChargedBy.Desi), (box.Desi, box.ActualKg, box.ChargedBy));
        Assert.Equal(81.2, box.FillPercent);   // 190·190·90 / 200·200·100 = 81.225 %
        Assert.Equal([new BoxContent("item-1", 1)], box.Contents);
        Assert.Null(box.Placements);
        Assert.Empty(result.Unplaced);
        Assert.Empty(result.Notes);
    }

    [Fact]
    public void Pack_order_returns_placements_only_when_asked()
    {
        var result = Packing.PackOrder([Item(100, 100, 100, quantity: 2)], [Box("b", 200, 100, 100)], includePlacements: true);

        var placements = Assert.Single(result.Boxes).Placements;
        Assert.NotNull(placements);
        Assert.Equal(
            [new PlacementResult("item-1", 1, 0, 0, 0, 100, 100, 100), new PlacementResult("item-1", 2, 100, 0, 0, 100, 100, 100)],
            placements);
    }

    [Fact]
    public void Pack_order_falls_back_to_sample_boxes_and_says_so()
    {
        var result = Packing.PackOrder([Item(150, 100, 50)]);

        Assert.Equal(BoxSource.Samples, result.BoxSource);
        Assert.StartsWith("sample-", Assert.Single(result.Boxes).BoxId, StringComparison.Ordinal);
        Assert.Contains(result.Notes, n => n.Contains("sample sizes", StringComparison.Ordinal));
    }

    [Fact]
    public void Pack_order_notes_when_outer_size_is_assumed()
    {
        var box = new BoxInput { Id = "inner-only", InnerLengthMm = 200, InnerWidthMm = 200, InnerHeightMm = 100 };

        var result = Packing.PackOrder([Item(190, 190, 90)], [box]);

        Assert.Equal(["inner-only: no outer size given, so desi uses the inner size and may be slightly low."], result.Notes);
    }

    [Fact]
    public void Pack_order_lists_units_that_fit_nowhere()
    {
        var result = Packing.PackOrder([Item(500, 100, 100)], [Box("small", 200, 200, 200)]);

        Assert.Empty(result.Boxes);
        Assert.Equal([new UnplacedResult("item-1", 1, "Does not fit in any box.")], result.Unplaced);
    }

    [Fact]
    public void Every_input_problem_is_reported_at_once_with_its_path()
    {
        ItemInput[] items = [Item(0, 100, 100), Item(100, 100, 100, grams: 0) with { Quantity = 0 }];
        BoxInput[] boxes =
        [
            new() { InnerLengthMm = 200, InnerWidthMm = 200, InnerHeightMm = 200, OuterLengthMm = 210 },
            Box("x", 200, 200, 200) with { OuterHeightMm = 150 },
        ];

        var ex = Assert.Throws<McpException>(() => Packing.PackOrder(items, boxes));

        Assert.StartsWith("3 problems: ", ex.Message, StringComparison.Ordinal);
        Assert.Contains("items[0].lengthMm is 0", ex.Message, StringComparison.Ordinal);
        Assert.Contains("items[1].weightG is 0", ex.Message, StringComparison.Ordinal);
        Assert.Contains("items[1].quantity is 0", ex.Message, StringComparison.Ordinal);
        Assert.Equal(0, _packer.Calls);

        var boxError = Assert.Throws<McpException>(() => Packing.PackOrder([Item(1, 1, 1)], boxes));
        Assert.Contains("boxes[0]: give all three outer sizes", boxError.Message, StringComparison.Ordinal);
        Assert.Contains("boxes[1]: the outer size 200×200×150 mm is smaller than the inner size 200×200×200 mm", boxError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Duplicate_ids_and_oversized_orders_are_rejected()
    {
        var dupe = Assert.Throws<McpException>(() => Packing.PackOrder([Item(1, 1, 1) with { Id = "a" }, Item(1, 1, 1) with { Id = "a" }]));
        Assert.Contains("items[1].id \"a\" is used twice", dupe.Message, StringComparison.Ordinal);

        var many = Assert.Throws<McpException>(() => Packing.PackOrder([Item(1, 1, 1, quantity: 400), Item(1, 1, 1, quantity: 101)]));
        Assert.Contains("501 units in total; at most 500", many.Message, StringComparison.Ordinal);

        Assert.Throws<McpException>(() => Packing.PackOrder([]));
    }

    // ---- compare_boxes ---------------------------------------------------------------------------------------

    [Fact]
    public void Compare_boxes_ranks_sizes_and_gives_the_difference_from_the_best()
    {
        var result = Packing.CompareBoxes(
            [Item(190, 190, 90)],
            [Box("tiny", 100, 100, 100), Box("cube", 200, 200, 200), Box("flat", 200, 200, 100)]);

        Assert.Equal("flat", result.BestBoxId);
        Assert.Equal(
            [("flat", 1, true, 2m, (decimal?)0m), ("cube", 2, true, 3m, 1m), ("tiny", 3, false, 0m, null)],
            result.Rows.Select(r => (r.BoxId, r.Rank, r.FitsAll, r.TotalChargeableWeight, r.DifferenceFromBest)));
        Assert.Equal(1, result.Rows[2].UnplacedUnits);
        Assert.Equal(3m, result.Rows[1].DesiPerBox);
        Assert.Equal((2m, (decimal?)0m), (result.Mixed.TotalChargeableWeight, result.Mixed.DifferenceFromBest));
    }

    [Fact]
    public void Compare_boxes_says_when_no_single_size_holds_the_order()
    {
        var result = Packing.CompareBoxes([Item(500, 100, 100)], [Box("small", 200, 200, 200)]);

        Assert.Null(result.BestBoxId);
        Assert.Contains(result.Notes, n => n.StartsWith("No single box size holds the whole order", StringComparison.Ordinal));
    }

    // ---- recommend_box_set -----------------------------------------------------------------------------------

    // Same hand-checked case as the planner tests: o1 is 1.5 kg; the best three sizes are B, C and D for 16.
    private const string NestedHistory = """
        order_id,product,length_mm,width_mm,height_mm,weight_g
        o1,small,90,90,90,1500
        o2,flat,190,190,90,100
        o3,cube,190,190,190,100
        o4,wide,290,290,100,100
        """;

    private static readonly BoxInput[] Nested =
        [Box("A", 100, 100, 100), Box("B", 200, 200, 200), Box("C", 300, 300, 300), Box("D", 200, 200, 100)];

    [Fact]
    public void Recommend_box_set_picks_sizes_groups_orders_and_reports_savings()
    {
        var result = Planning.RecommendBoxSet(3, history: NestedHistory, candidateBoxes: Nested, currentBoxes: [Box("big", 300, 300, 300)]);

        Assert.Equal((4, 4, "given"), (result.Orders, result.Candidates, result.CandidateSource));
        Assert.Equal(16m, result.Recommended.TotalChargeableWeight);
        Assert.Equal(["B", "C", "D"], result.Recommended.Boxes.Select(b => b.BoxId));
        Assert.Equal([1, 1, 2], result.Recommended.Boxes.Select(b => b.Orders));
        Assert.Equal(["o1", "o2"], result.OrdersByBox["D"]);
        Assert.Equal(new SavingsResult(4, 36m, 16m, 20m, 55.6m), result.Savings);
        Assert.Equal(36m, result.Current!.TotalChargeableWeight);
        Assert.Null(result.OrderDetails);
        // 4 orders × 4 candidates + 4 × 1 current box = 20 pairs; 6 are ruled out by size alone (o2 → A; o3 → A, D;
        // o4 → A, B, D), so the packer runs 14 times.
        Assert.Equal(14, result.PackCalls);
    }

    [Fact]
    public void Recommend_box_set_reads_a_file_and_returns_order_details_on_request()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pakt-history-{Guid.NewGuid():N}.csv");
        File.WriteAllText(path, NestedHistory);
        try
        {
            var result = Planning.RecommendBoxSet(3, historyFile: path, candidateBoxes: Nested, includeOrderDetails: true);

            Assert.Equal(
                [new OrderLine("o1", "D", 1, 2m), new OrderLine("o2", "D", 1, 2m), new OrderLine("o3", "B", 1, 3m), new OrderLine("o4", "C", 1, 9m)],
                result.OrderDetails);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Recommend_box_set_generates_candidates_when_none_are_given()
    {
        var result = Planning.RecommendBoxSet(2, history: NestedHistory);

        Assert.Equal("generated", result.CandidateSource);
        Assert.Equal(2, result.Recommended.Boxes.Count);
        Assert.Contains(result.Notes, n => n.StartsWith("Candidate sizes were generated", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, null, "either as text in history or as a file path in historyFile")]
    [InlineData("x", "/tmp/x.csv", "either as text in history or as a file path in historyFile")]
    [InlineData(null, "orders.csv", "is not an absolute path")]
    [InlineData(null, "/definitely/not/here/orders.csv", "does not exist")]
    [InlineData("order_id,product\n1,a", null, "The header is missing: length_mm, width_mm, height_mm, weight_g")]
    public void Recommend_box_set_explains_history_problems(string? history, string? file, string expected)
    {
        var ex = Assert.Throws<McpException>(() => Planning.RecommendBoxSet(2, history, file));

        Assert.Contains(expected, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Recommend_box_set_checks_box_count()
    {
        var ex = Assert.Throws<McpException>(() => Planning.RecommendBoxSet(0, history: NestedHistory));

        Assert.Equal("boxCount is 0 but must be between 1 and 20.", ex.Message);
    }
}

public class EngineErrorTests
{
    private sealed class RejectingPacker : Pakt.Engine.IPacker
    {
        public Pakt.Engine.PackResult Pack(Pakt.Engine.PackRequest request) =>
            throw new ArgumentException("Box 'b' has a weight limit below its tare.");
    }

    [Fact]
    public void Engine_rejections_become_tool_errors_with_the_engines_message()
    {
        var tools = new PackingTools(new RejectingPacker());
        ItemInput[] items = [new() { LengthMm = 1, WidthMm = 1, HeightMm = 1, WeightG = 1 }];

        var ex = Assert.Throws<McpException>(() => tools.PackOrder(items));

        Assert.Equal("Box 'b' has a weight limit below its tare.", ex.Message);
        Assert.Contains("between 1 and 20", Assert.Throws<McpException>(() => tools.PackOrder(items, maxBoxes: 21)).Message, StringComparison.Ordinal);
    }
}

public class IdDefaultTests
{
    [Fact]
    public void Ids_default_to_unique_names_then_to_positions()
    {
        var items = InputMapper.Items(
        [
            new ItemInput { Name = "Kupa", LengthMm = 1, WidthMm = 1, HeightMm = 1, WeightG = 1 },
            new ItemInput { Name = "Mum", LengthMm = 1, WidthMm = 1, HeightMm = 1, WeightG = 1 },
            new ItemInput { Name = "Mum", LengthMm = 1, WidthMm = 1, HeightMm = 1, WeightG = 1 },
            new ItemInput { LengthMm = 1, WidthMm = 1, HeightMm = 1, WeightG = 1 },
            new ItemInput { Id = "x", Name = "Kupa", LengthMm = 1, WidthMm = 1, HeightMm = 1, WeightG = 1 },
        ]);

        Assert.Equal(["item-1", "item-2", "item-3", "item-4", "x"], items.Select(i => i.Id));

        var named = InputMapper.Items([new ItemInput { Name = "Kupa", LengthMm = 1, WidthMm = 1, HeightMm = 1, WeightG = 1 }]);
        Assert.Equal("Kupa", Assert.Single(named).Id);
    }
}
