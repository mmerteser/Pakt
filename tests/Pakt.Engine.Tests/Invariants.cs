namespace Pakt.Engine.Tests;

/// <summary>What must hold for every packing the engine returns, whatever the request.</summary>
internal static class Invariants
{
    public static void Check(PackRequest request, PackResult result)
    {
        CheckOne(request, result);
        foreach (var alternative in result.Alternatives)
        {
            var only = request with { Boxes = request.Boxes.Where(b => b.Id == alternative.BoxTypeId).ToArray() };
            Assert.Single(only.Boxes);
            CheckOne(only, alternative.Result);
            Assert.Empty(alternative.Result.Alternatives);
        }
    }

    private static void CheckOne(PackRequest request, PackResult result)
    {
        var items = request.Items.ToDictionary(i => i.Id);
        var boxes = request.Boxes.ToDictionary(b => b.Id);
        var options = request.Options ?? new PackOptions();

        Assert.True(result.Boxes.Count <= (options.AllowMultipleBoxes ? options.MaxBoxes : 1), "too many boxes");

        // Every unit appears exactly once: placed in one box or unplaced with a reason.
        var seen = new List<(string ItemId, int Unit)>();
        seen.AddRange(result.Boxes.SelectMany(b => b.Placements).Select(p => (p.ItemId, p.Unit)));
        seen.AddRange(result.Unplaced.Select(u => (u.ItemId, u.Unit)));
        var expected = request.Items.SelectMany(i => Enumerable.Range(1, i.Quantity).Select(u => (i.Id, u)));
        Assert.Equal(expected.Order(), seen.Order());
        Assert.All(result.Unplaced, u => Assert.False(string.IsNullOrWhiteSpace(u.Reason)));

        foreach (var packed in result.Boxes)
        {
            var box = boxes[packed.BoxTypeId];
            Assert.NotEmpty(packed.Placements);

            foreach (var p in packed.Placements)
            {
                var item = items[p.ItemId];

                // The placed size is a rotation of the item, and "this side up" keeps the height vertical.
                Assert.Equal(Dimensions(item.Size), Dimensions(p.Size));
                if (item.Orientation == Orientation.KeepUpright)
                {
                    Assert.Equal(item.Size.HeightMm, p.Size.HeightMm);
                }

                // Inside the walls.
                Assert.True(p.X >= 0 && p.Y >= 0 && p.Z >= 0, $"{p} starts outside the box");
                Assert.True(p.X + p.Size.LengthMm <= box.Inner.LengthMm, $"{p} crosses the length of {box.Id}");
                Assert.True(p.Y + p.Size.WidthMm <= box.Inner.WidthMm, $"{p} crosses the width of {box.Id}");
                Assert.True(p.Z + p.Size.HeightMm <= box.Inner.HeightMm, $"{p} crosses the height of {box.Id}");
            }

            // No two units share space.
            for (var i = 0; i < packed.Placements.Count; i++)
            {
                for (var j = i + 1; j < packed.Placements.Count; j++)
                {
                    Assert.False(Overlap(packed.Placements[i], packed.Placements[j]), $"{packed.Placements[i]} overlaps {packed.Placements[j]}");
                }
            }

            // Nothing floats: a unit off the floor rests at least 60% on units right below it.
            foreach (var p in packed.Placements.Where(p => p.Z > 0))
            {
                long supported = packed.Placements
                    .Where(q => q.Z + q.Size.HeightMm == p.Z)
                    .Sum(q => FootprintOverlap(p, q));
                Assert.True(supported * 5 >= (long)p.Size.LengthMm * p.Size.WidthMm * 3, $"{p} is not supported");
            }

            // Weight: gross is contents plus tare, within the limit.
            var gross = box.TareWeightGrams + packed.Placements.Sum(p => items[p.ItemId].WeightGrams);
            Assert.Equal(gross, packed.GrossWeightGrams);
            if (box.MaxWeightGrams is { } max)
            {
                Assert.True(gross <= max, $"{box.Id} weighs {gross} g over its limit of {max} g");
            }

            // Cost is computed the documented way.
            Assert.Equal(Desi.Volumetric(box.Outer, request.Carrier), packed.Desi);
            Assert.Equal(Desi.Chargeable(box.Outer, gross, request.Carrier), packed.ChargeableWeight);
            var fill = (double)packed.Placements.Sum(p => p.Size.VolumeMm3) / box.Inner.VolumeMm3;
            Assert.Equal(fill, packed.FillRatio, 4);
        }

        Assert.Equal(result.Boxes.Sum(b => b.ChargeableWeight), result.TotalChargeableWeight);
    }

    private static int[] Dimensions(Size s) => new[] { s.LengthMm, s.WidthMm, s.HeightMm }.Order().ToArray();

    private static bool Overlap(Placement a, Placement b) =>
        a.X < b.X + b.Size.LengthMm && b.X < a.X + a.Size.LengthMm &&
        a.Y < b.Y + b.Size.WidthMm && b.Y < a.Y + a.Size.WidthMm &&
        a.Z < b.Z + b.Size.HeightMm && b.Z < a.Z + a.Size.HeightMm;

    private static long FootprintOverlap(Placement a, Placement b)
    {
        long dx = Math.Min(a.X + a.Size.LengthMm, b.X + b.Size.LengthMm) - Math.Max(a.X, b.X);
        long dy = Math.Min(a.Y + a.Size.WidthMm, b.Y + b.Size.WidthMm) - Math.Max(a.Y, b.Y);
        return dx > 0 && dy > 0 ? dx * dy : 0;
    }
}
