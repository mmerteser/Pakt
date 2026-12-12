namespace Pakt.Engine.Tests;

/// <summary>Small orders whose best packing is worked out by hand in the comments.</summary>
public class PackerKnownCaseTests
{
    private static readonly CarrierRule Standard = new("standard", "Standard", 3000, DesiRounding.UpToWhole);

    private static readonly IPacker Packer = new Packer();

    private static Size Cube(int mm) => new(mm, mm, mm);

    private static BoxType Box(string id, Size inner, Size outer, int tare = 0, int? max = null) =>
        new(id, id, inner, outer, tare, max);

    private static PackResult Pack(Item[] items, BoxType[] boxes, PackOptions? options = null)
    {
        var request = new PackRequest(items, boxes, Standard, options);
        var result = Packer.Pack(request);
        Invariants.Check(request, result);
        return result;
    }

    [Fact]
    public void Picks_the_box_with_the_lowest_desi()
    {
        // small: 26 × 21 × 16 cm = 8736 cm³ → 2.91 → 3 desi; large: 41 × 31 × 31 cm = 39401 cm³ → 13.13 → 14 desi.
        var small = Box("small", new Size(250, 200, 150), new Size(260, 210, 160), tare: 100);
        var large = Box("large", new Size(400, 300, 300), new Size(410, 310, 310), tare: 250);
        var mug = new Item("mug", "Mug", new Size(200, 150, 100), 500);

        var result = Pack([mug], [large, small]);

        var box = Assert.Single(result.Boxes);
        Assert.Equal("small", box.BoxTypeId);
        Assert.Equal(3m, box.Desi);
        Assert.Equal(600, box.GrossWeightGrams);
        Assert.Equal(3m, result.TotalChargeableWeight);
        Assert.Empty(result.Unplaced);
    }

    [Fact]
    public void Heavy_parcels_are_charged_by_kilograms_including_tare()
    {
        // 11 × 11 × 11 cm → 0.44 → 1 desi, but 4800 g + 300 g tare = 5.1 kg → 6.
        var box = Box("b", Cube(100), Cube(110), tare: 300);
        var dumbbell = new Item("dumbbell", "Dumbbell", Cube(90), 4800);

        var result = Pack([dumbbell], [box]);

        Assert.Equal(5100, result.Boxes[0].GrossWeightGrams);
        Assert.Equal(1m, result.Boxes[0].Desi);
        Assert.Equal(6m, result.TotalChargeableWeight);
    }

    [Theory]
    [InlineData(Orientation.Any, "low", 4)]
    [InlineData(Orientation.KeepUpright, "tall", 5)]
    public void This_side_up_rules_out_lying_a_unit_down(Orientation orientation, string expectedBox, int expectedDesi)
    {
        // A bottle 10 × 10 × 30 cm. low: 36 × 16 × 16 cm → 3.07 → 4 desi, but only 15 cm high inside.
        // tall: 21 × 21 × 33 cm → 4.85 → 5 desi.
        var low = Box("low", new Size(350, 150, 150), new Size(360, 160, 160));
        var tall = Box("tall", new Size(200, 200, 320), new Size(210, 210, 330));
        var bottle = new Item("bottle", "Bottle", new Size(100, 100, 300), 900, Orientation: orientation);

        var result = Pack([bottle], [tall, low]);

        Assert.Equal(expectedBox, Assert.Single(result.Boxes).BoxTypeId);
        Assert.Equal(expectedDesi, result.TotalChargeableWeight);
        var placement = Assert.Single(result.Boxes[0].Placements);
        if (orientation == Orientation.KeepUpright)
        {
            Assert.Equal(300, placement.Size.HeightMm);
        }
    }

    [Fact]
    public void Splits_into_two_boxes_when_that_is_cheaper_than_one_huge_box()
    {
        // cube: 32³ cm → 10.92 → 11 desi each, 22 for two. huge: 70³ cm → 114.33 → 115 desi.
        var cube = Box("cube", Cube(310), Cube(320));
        var huge = Box("huge", Cube(690), Cube(700));
        var drum = new Item("drum", "Drum", Cube(300), 1000, Quantity: 2);

        var result = Pack([drum], [huge, cube]);

        Assert.Equal(["cube", "cube"], result.Boxes.Select(b => b.BoxTypeId));
        Assert.Equal(22m, result.TotalChargeableWeight);
    }

    [Fact]
    public void On_equal_cost_fewer_boxes_win()
    {
        // Two cubes: 2 × 11 = 22 desi. double: 62 × 32 × 32 cm = 63488 cm³ → 21.16 → 22 desi. Equal, so one box.
        var cube = Box("cube", Cube(310), Cube(320));
        var twin = Box("double", new Size(610, 310, 310), new Size(620, 320, 320));
        var drum = new Item("drum", "Drum", Cube(300), 1000, Quantity: 2);

        var result = Pack([drum], [cube, twin]);

        Assert.Equal("double", Assert.Single(result.Boxes).BoxTypeId);
        Assert.Equal(22m, result.TotalChargeableWeight);
    }

    [Fact]
    public void Units_fill_a_box_exactly()
    {
        // Eight 10 cm cubes are a 20 cm cube.
        var box = Box("b", Cube(200), Cube(210));
        var dice = new Item("die", "Die", Cube(100), 50, Quantity: 8);

        var result = Pack([dice], [box]);

        Assert.Equal(1.0, Assert.Single(result.Boxes).FillRatio);
        Assert.Equal(8, result.Boxes[0].Placements.Count);
    }

    [Fact]
    public void The_weight_limit_includes_tare_and_forces_a_second_box()
    {
        // Limit 2500 g with 300 g tare leaves 2200 g: two 1 kg books per box.
        var box = Box("b", new Size(400, 300, 200), new Size(410, 310, 210), tare: 300, max: 2500);
        var book = new Item("book", "Book", new Size(200, 150, 40), 1000, Quantity: 4);

        var result = Pack([book], [box]);

        Assert.Equal(2, result.Boxes.Count);
        Assert.All(result.Boxes, b => Assert.Equal(2300, b.GrossWeightGrams));
    }

    [Fact]
    public void A_unit_larger_than_every_box_is_unplaced_with_a_reason()
    {
        var box = Box("b", Cube(300), Cube(310));
        var rug = new Item("rug", "Rug", new Size(1200, 100, 100), 2000);
        var cup = new Item("cup", "Cup", Cube(80), 200);

        var result = Pack([rug, cup], [box]);

        var unplaced = Assert.Single(result.Unplaced);
        Assert.Equal(("rug", 1, "Does not fit in any box."), (unplaced.ItemId, unplaced.Unit, unplaced.Reason));
        Assert.Equal("cup", Assert.Single(Assert.Single(result.Boxes).Placements).ItemId);
    }

    [Fact]
    public void A_unit_too_heavy_for_every_box_is_unplaced_with_a_reason()
    {
        var box = Box("b", Cube(300), Cube(310), tare: 200, max: 2000);
        var anvil = new Item("anvil", "Anvil", Cube(100), 1900);

        var result = Pack([anvil], [box]);

        Assert.Empty(result.Boxes);
        Assert.Equal("Too heavy for every box it fits in.", Assert.Single(result.Unplaced).Reason);
        Assert.Equal(0m, result.TotalChargeableWeight);
    }

    [Fact]
    public void Units_beyond_the_box_limit_are_unplaced()
    {
        var box = Box("cube", Cube(310), Cube(320));
        var drum = new Item("drum", "Drum", Cube(300), 1000, Quantity: 3);

        var result = Pack([drum], [box], new PackOptions(MaxBoxes: 2));

        Assert.Equal(2, result.Boxes.Count);
        var unplaced = Assert.Single(result.Unplaced);
        Assert.Equal("No room left within the limit of 2 boxes.", unplaced.Reason);
    }

    [Fact]
    public void With_multiple_boxes_off_the_rest_is_unplaced()
    {
        var box = Box("cube", Cube(310), Cube(320));
        var drum = new Item("drum", "Drum", Cube(300), 1000, Quantity: 2);

        var result = Pack([drum], [box], new PackOptions(AllowMultipleBoxes: false));

        Assert.Single(result.Boxes);
        Assert.StartsWith("Does not fit in the same box as the rest", Assert.Single(result.Unplaced).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Alternatives_show_each_box_type_on_its_own()
    {
        var cube = Box("cube", Cube(310), Cube(320));
        var twin = Box("double", new Size(610, 310, 310), new Size(620, 320, 320));
        var drum = new Item("drum", "Drum", Cube(300), 1000, Quantity: 2);

        var result = Pack([drum], [cube, twin]);

        Assert.Equal(["cube", "double"], result.Alternatives.Select(a => a.BoxTypeId));
        Assert.Equal(22m, result.Alternatives[0].Result.TotalChargeableWeight);
        Assert.Equal(2, result.Alternatives[0].Result.Boxes.Count);
        Assert.Single(result.Alternatives[1].Result.Boxes);
    }

    [Fact]
    public void An_empty_order_needs_no_box()
    {
        var result = Pack([new Item("none", "None", Cube(100), 100, Quantity: 0)], [Box("b", Cube(200), Cube(210))]);

        Assert.Empty(result.Boxes);
        Assert.Empty(result.Unplaced);
        Assert.Equal(0m, result.TotalChargeableWeight);
    }

    [Fact]
    public void Without_boxes_every_unit_is_unplaced()
    {
        var result = Pack([new Item("cup", "Cup", Cube(80), 200, Quantity: 2)], []);

        Assert.Equal(2, result.Unplaced.Count);
        Assert.All(result.Unplaced, u => Assert.Equal("No boxes were given.", u.Reason));
    }

    [Fact]
    public void Units_are_numbered_from_one_and_placed_largest_first()
    {
        var box = Box("b", new Size(400, 300, 300), new Size(410, 310, 310));
        var small = new Item("small", "Small", Cube(50), 100, Quantity: 2);
        var big = new Item("big", "Big", new Size(300, 200, 100), 800);

        var result = Pack([small, big], [box]);

        Assert.Equal([("big", 1), ("small", 1), ("small", 2)], result.Boxes[0].Placements.Select(p => (p.ItemId, p.Unit)));
        Assert.Equal((0, 0, 0), (result.Boxes[0].Placements[0].X, result.Boxes[0].Placements[0].Y, result.Boxes[0].Placements[0].Z));
    }
}
