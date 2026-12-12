using Pakt.Engine;

namespace Pakt.Planning.Tests;

public class CandidateGridTests
{
    private static HistoricalOrder Order(string id, params Item[] items) => new(id, items);

    private static Item Unit(int l, int w, int h, int qty = 1, Orientation o = Orientation.Any) =>
        new($"{l}x{w}x{h}", "x", new Size(l, w, h), 100, qty, o);

    [Fact]
    public void Envelope_lays_free_items_on_their_smallest_side()
    {
        // 100 × 300 × 200 → footprint 300 × 200, height 100. Volume fill at 0.8 would ask 125 mm, but one unit
        // stacked flat is only 100 mm tall, and that always fits.
        var envelope = CandidateGrid.Envelope(Order("1", Unit(100, 300, 200)), 0.8);

        Assert.Equal(new Size(300, 200, 100), envelope);
    }

    [Fact]
    public void Envelope_height_follows_volume_and_never_exceeds_the_flat_stack()
    {
        // Four 300 × 200 × 100 units: volume 24 000 000 mm³ / (0.8 × 300 × 200) = 500 mm, but the stack is 400 mm.
        Assert.Equal(new Size(300, 200, 400), CandidateGrid.Envelope(Order("1", Unit(300, 200, 100, qty: 4)), 0.8));

        // Two 300 × 200 × 100 units and one 100 × 100 × 100: tallest 100, volume 13 000 000 / 48 000 = 271, stack 300.
        Assert.Equal(new Size(300, 200, 271), CandidateGrid.Envelope(Order("1", Unit(300, 200, 100, qty: 2), Unit(100, 100, 100)), 0.8));
    }

    [Fact]
    public void Envelope_keeps_upright_items_standing()
    {
        // A 100 × 80 × 300 bottle that must stay upright needs 300 mm of height.
        var envelope = CandidateGrid.Envelope(Order("1", Unit(100, 80, 300, o: Orientation.KeepUpright)), 0.8);

        Assert.Equal(new Size(100, 80, 300), envelope);
    }

    [Fact]
    public void Generate_rounds_up_to_the_grid_adds_walls_and_removes_duplicates()
    {
        var boxes = CandidateGrid.Generate(
            [Order("1", Unit(290, 190, 95)), Order("2", Unit(281, 183, 99)), Order("3", Unit(100, 100, 100))],
            new CandidateGridOptions(StepMm: 20, WallMm: 5));

        Assert.Equal(2, boxes.Count);
        Assert.Equal(new Size(100, 100, 100), boxes[0].Inner);
        Assert.Equal(new Size(300, 200, 100), boxes[1].Inner);
        Assert.Equal(new Size(310, 210, 110), boxes[1].Outer);
        Assert.Equal("300x200x100", boxes[1].Id);
    }

    [Fact]
    public void Generate_thins_to_the_limit_keeping_smallest_largest_and_a_box_that_covers_all()
    {
        // Ten envelopes: a long thin one and growing cubes. The covering box takes the longest length of all.
        var orders = Enumerable.Range(1, 9).Select(i => Order($"{i}", Unit(i * 100, i * 100, i * 100)))
            .Append(Order("long", Unit(1500, 100, 100)))
            .ToArray();

        var boxes = CandidateGrid.Generate(orders, new CandidateGridOptions(StepMm: 100, WallMm: 0, MaxCandidates: 4));

        Assert.Equal(4, boxes.Count);
        Assert.Equal(new Size(100, 100, 100), boxes[0].Inner);
        Assert.Equal(new Size(900, 900, 900), boxes[2].Inner);
        Assert.Equal(new Size(1500, 900, 900), boxes[3].Inner);
    }

    [Fact]
    public void Generate_is_deterministic()
    {
        var orders = Enumerable.Range(1, 200)
            .Select(i => Order($"{i}", Unit(50 + (i * 37 % 300), 40 + (i * 53 % 200), 10 + (i * 29 % 150), qty: 1 + (i % 3))))
            .ToArray();

        var a = CandidateGrid.Generate(orders);
        var b = CandidateGrid.Generate(orders.Reverse().Reverse().ToArray());

        Assert.Equal(30, a.Count);
        Assert.Equal(a, b);
    }
}
