namespace Pakt.Engine.Packing;

/// <summary>One physical unit of an order line, ready for placement.</summary>
/// <param name="Index">Position in the engine's packing order; also the unit's identity inside a search.</param>
/// <param name="Item">The order line this unit belongs to.</param>
/// <param name="ItemIndex">Index of <paramref name="Item"/> in the request.</param>
/// <param name="Unit">1-based unit number within the order line.</param>
/// <param name="Orientations">Distinct rotated sizes the unit may take, most stable (lowest) first.</param>
internal sealed record PackUnit(int Index, Item Item, int ItemIndex, int Unit, Size[] Orientations)
{
    public long VolumeMm3 => Item.Size.VolumeMm3;

    public int WeightGrams => Item.WeightGrams;

    /// <summary>Whether the unit fits an empty box of the given inner size in at least one allowed orientation.</summary>
    public bool FitsInside(Size inner)
    {
        foreach (var o in Orientations)
        {
            if (o.LengthMm <= inner.LengthMm && o.WidthMm <= inner.WidthMm && o.HeightMm <= inner.HeightMm)
            {
                return true;
            }
        }

        return false;
    }

    public static Size[] OrientationsOf(Size size, Orientation orientation)
    {
        var (l, w, h) = (size.LengthMm, size.WidthMm, size.HeightMm);
        Size[] candidates = orientation switch
        {
            Orientation.KeepUpright => [new(l, w, h), new(w, l, h)],
            Orientation.Any =>
            [
                new(l, w, h), new(w, l, h),
                new(l, h, w), new(h, l, w),
                new(w, h, l), new(h, w, l),
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, null),
        };

        // Lowest height first keeps layers flat and units resting on their largest face;
        // then the longer footprint first. The stable sort keeps the order deterministic.
        return candidates
            .Distinct()
            .OrderBy(s => s.HeightMm)
            .ThenByDescending(s => s.LengthMm)
            .ToArray();
    }
}
