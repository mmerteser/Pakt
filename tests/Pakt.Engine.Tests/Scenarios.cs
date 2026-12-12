namespace Pakt.Engine.Tests;

/// <summary>Reference orders shared by the performance check and the hand-run benchmark in docs/gunluk.md.</summary>
internal static class Scenarios
{
    /// <summary>The performance target: 50 units over 8 order lines, 10 box types. Sizes are made up.</summary>
    public static PackRequest FiftyUnitsTenBoxes()
    {
        Item[] items =
        [
            new("kettle", "Kettle", new Size(240, 180, 250), 1300, 3, Orientation.KeepUpright),
            new("pan", "Pan", new Size(300, 300, 80), 1100, 4),
            new("mug", "Mug", new Size(120, 90, 100), 350, 12),
            new("bottle", "Bottle", new Size(80, 80, 280), 900, 6, Orientation.KeepUpright),
            new("towel", "Towel", new Size(300, 200, 60), 400, 8),
            new("candle", "Candle", new Size(90, 90, 110), 300, 9),
            new("tray", "Tray", new Size(400, 280, 30), 700, 2),
            new("lamp", "Lamp", new Size(200, 200, 400), 1600, 6, Orientation.KeepUpright),
        ];

        var boxes = Enumerable.Range(0, 10)
            .Select(i =>
            {
                var inner = new Size(200 + 50 * i, 150 + 40 * i, 120 + 35 * i);
                var outer = new Size(inner.LengthMm + 10, inner.WidthMm + 10, inner.HeightMm + 10);
                return new BoxType($"box-{i + 1}", $"Box {i + 1}", inner, outer, 150 + 40 * i, 30000);
            })
            .ToArray();

        return new PackRequest(items, boxes, new CarrierRule("standard", "Standard"));
    }

    /// <summary>The planner's typical call: a small order against one candidate box.</summary>
    public static PackRequest FiveUnitsOneBox() => new(
        [
            new("mug", "Mug", new Size(120, 90, 100), 350, 3),
            new("book", "Book", new Size(210, 150, 20), 250, 2),
        ],
        [new BoxType("box", "Box", new Size(300, 220, 150), new Size(310, 230, 160), 200, 20000)],
        new CarrierRule("standard", "Standard"));
}
