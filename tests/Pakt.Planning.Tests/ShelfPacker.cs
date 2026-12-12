using Pakt.Engine;

namespace Pakt.Testing;

/// <summary>
/// A small, predictable <see cref="IPacker"/> for tests: shelf packing (rows along length, rows stacked along width,
/// layers along height). It is valid (no overlaps, nothing sticks out, weight limits kept) but not clever,
/// so expected results can be worked out by hand.
/// </summary>
/// <remarks>
/// One box: every box type is tried alone with all units; the lowest chargeable weight wins, ties keep the earlier type.
/// If no single box holds everything and several boxes are allowed, boxes of the largest type are filled in turn.
/// </remarks>
internal sealed class ShelfPacker : IPacker
{
    private int _calls;

    public int Calls => _calls;

    public PackResult Pack(PackRequest request)
    {
        Interlocked.Increment(ref _calls);
        var options = request.Options ?? new PackOptions();
        var units = request.Items
            .SelectMany(static item => Enumerable.Range(1, item.Quantity).Select(n => (item, unit: n)))
            .OrderByDescending(static u => u.item.Size.VolumeMm3)
            .ThenBy(static u => u.item.Id, StringComparer.Ordinal)
            .ThenBy(static u => u.unit)
            .ToList();

        PackedBox? best = null;
        foreach (var box in request.Boxes)
        {
            var (packed, rest) = Fill(box, units, request.Carrier);
            if (rest.Count == 0 && (best is null || packed.ChargeableWeight < best.ChargeableWeight))
            {
                best = packed;
            }
        }

        if (best is not null)
        {
            return new PackResult([best], best.ChargeableWeight, []);
        }

        var boxes = new List<PackedBox>();
        var unplaced = new List<UnplacedUnit>();
        var remaining = units;
        if (options.AllowMultipleBoxes && request.Boxes.Count > 0)
        {
            var largest = request.Boxes.OrderByDescending(static b => b.Inner.VolumeMm3).First();
            while (remaining.Count > 0 && boxes.Count < options.MaxBoxes)
            {
                var (packed, rest) = Fill(largest, remaining, request.Carrier);
                if (packed.Placements.Count == 0)
                {
                    break;
                }

                boxes.Add(packed);
                remaining = rest;
            }
        }

        unplaced.AddRange(remaining.Select(static u => new UnplacedUnit(u.item.Id, u.unit, "Does not fit in any box.")));
        return new PackResult(boxes, boxes.Sum(static b => b.ChargeableWeight), unplaced);
    }

    private static (PackedBox Packed, List<(Item item, int unit)> Remaining) Fill(
        BoxType box, List<(Item item, int unit)> units, CarrierRule carrier)
    {
        var placements = new List<Placement>();
        var rest = new List<(Item, int)>();
        var weight = box.TareWeightGrams;
        int x = 0, y = 0, z = 0, rowDepth = 0, layerHeight = 0;
        long volume = 0;

        foreach (var (item, unit) in units)
        {
            if (box.MaxWeightGrams is { } max && weight + item.WeightGrams > max)
            {
                rest.Add((item, unit));
                continue;
            }

            Size? placedSize = null;
            foreach (var size in Orientations(item))
            {
                // Same row, new row, new layer: the first that fits wins.
                if (Fits(x, y, z, size, box.Inner))
                {
                    placedSize = size;
                }
                else if (Fits(0, y + rowDepth, z, size, box.Inner))
                {
                    (x, y, rowDepth) = (0, y + rowDepth, 0);
                    placedSize = size;
                }
                else if (Fits(0, 0, z + layerHeight, size, box.Inner))
                {
                    (x, y, z, rowDepth, layerHeight) = (0, 0, z + layerHeight, 0, 0);
                    placedSize = size;
                }

                if (placedSize is not null)
                {
                    break;
                }
            }

            if (placedSize is not { } s)
            {
                rest.Add((item, unit));
                continue;
            }

            placements.Add(new Placement(item.Id, unit, x, y, z, s));
            x += s.LengthMm;
            rowDepth = Math.Max(rowDepth, s.WidthMm);
            layerHeight = Math.Max(layerHeight, s.HeightMm);
            weight += item.WeightGrams;
            volume += s.VolumeMm3;
        }

        var desi = Desi.Volumetric(box.Outer, carrier);
        var chargeable = placements.Count == 0 ? 0m : Desi.Chargeable(box.Outer, weight, carrier);
        var packed = new PackedBox(box.Id, placements, weight, desi, chargeable, (double)volume / box.Inner.VolumeMm3);
        return (packed, rest);
    }

    private static bool Fits(int x, int y, int z, Size s, Size inner) =>
        x + s.LengthMm <= inner.LengthMm && y + s.WidthMm <= inner.WidthMm && z + s.HeightMm <= inner.HeightMm;

    private static IEnumerable<Size> Orientations(Item item)
    {
        var (l, w, h) = (item.Size.LengthMm, item.Size.WidthMm, item.Size.HeightMm);
        yield return new Size(l, w, h);
        yield return new Size(w, l, h);
        if (item.Orientation == Orientation.KeepUpright)
        {
            yield break;
        }

        yield return new Size(l, h, w);
        yield return new Size(h, l, w);
        yield return new Size(w, h, l);
        yield return new Size(h, w, l);
    }
}
