using Pakt.Engine;

namespace Pakt.Planning;

/// <summary>Settings for <see cref="CandidateGrid.Generate"/>.</summary>
/// <param name="StepMm">Inner sizes are rounded up to a multiple of this many millimetres.</param>
/// <param name="WallMm">
/// Wall thickness used to derive the outer size: outer = inner + 2 × wall on every side.
/// An assumption the caller should replace with the real board thickness when known.
/// </param>
/// <param name="MaxCandidates">At most this many candidate sizes are produced.</param>
/// <param name="TargetFill">
/// How full the estimated envelope should be; the height is stretched so that the order's volume
/// fills this share of the box. Lower values give roomier candidates.
/// </param>
public sealed record CandidateGridOptions(
    int StepMm = 20,
    int WallMm = 5,
    int MaxCandidates = 30,
    double TargetFill = 0.8);

/// <summary>
/// Proposes candidate box sizes from an order history when the seller has not given any.
/// </summary>
/// <remarks>
/// Each order gets an envelope: length and width are the largest footprint any unit needs, and the height is the
/// larger of the tallest unit and the height at which the order's volume fills <see cref="CandidateGridOptions.TargetFill"/>
/// of the footprint (never taller than all units stacked flat). Envelopes are rounded up to the grid step and de-duplicated.
/// If more remain than allowed, envelopes are picked at evenly spaced positions by volume (smallest and largest always kept)
/// and one box that covers every envelope is added. The packer decides later which orders really fit.
/// </remarks>
public static class CandidateGrid
{
    public static IReadOnlyList<BoxType> Generate(IReadOnlyList<HistoricalOrder> orders, CandidateGridOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(orders);
        options ??= new CandidateGridOptions();
        if (options.StepMm <= 0 || options.WallMm < 0 || options.MaxCandidates < 1
            || options.TargetFill is <= 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options), "Step must be positive, wall non-negative, max candidates at least 1 and target fill in (0, 1].");
        }

        var envelopes = orders
            .Where(static o => o.Items.Count > 0)
            .Select(o => RoundUp(Envelope(o, options.TargetFill), options.StepMm))
            .Distinct()
            .OrderBy(static s => s.VolumeMm3)
            .ThenBy(static s => s.LengthMm)
            .ThenBy(static s => s.WidthMm)
            .ThenBy(static s => s.HeightMm)
            .ToList();

        var chosen = envelopes.Count <= options.MaxCandidates ? envelopes : Thin(envelopes, options.MaxCandidates);
        return chosen.Select(inner => ToBox(inner, options.WallMm)).ToArray();
    }

    /// <summary>The estimated inner size an order needs, with length ≥ width.</summary>
    internal static Size Envelope(HistoricalOrder order, double targetFill)
    {
        long volume = 0;
        int length = 0, width = 0, tallest = 0;
        long stacked = 0;
        foreach (var item in order.Items)
        {
            // Footprint and height: free items lie on their smallest side, upright items keep their height.
            int a, b, c;
            if (item.Orientation == Orientation.KeepUpright)
            {
                a = Math.Max(item.Size.LengthMm, item.Size.WidthMm);
                b = Math.Min(item.Size.LengthMm, item.Size.WidthMm);
                c = item.Size.HeightMm;
            }
            else
            {
                int[] d = [item.Size.LengthMm, item.Size.WidthMm, item.Size.HeightMm];
                Array.Sort(d);
                (a, b, c) = (d[2], d[1], d[0]);
            }

            length = Math.Max(length, a);
            width = Math.Max(width, b);
            tallest = Math.Max(tallest, c);
            stacked += (long)c * item.Quantity;
            volume += item.Size.VolumeMm3 * item.Quantity;
        }

        var byVolume = (long)Math.Ceiling(volume / (targetFill * length * width));
        var height = (int)Math.Min(stacked, Math.Max(tallest, byVolume));
        return new Size(length, width, height);
    }

    private static Size RoundUp(Size size, int step)
    {
        static int Up(int value, int step) => (value + step - 1) / step * step;
        return new Size(Up(size.LengthMm, step), Up(size.WidthMm, step), Up(size.HeightMm, step));
    }

    private static List<Size> Thin(List<Size> sorted, int max)
    {
        var cover = new Size(
            sorted.Max(static s => s.LengthMm),
            sorted.Max(static s => s.WidthMm),
            sorted.Max(static s => s.HeightMm));
        var needsCover = !sorted.Contains(cover);
        var picks = needsCover ? max - 1 : max;

        var result = new List<Size>();
        if (picks == 1)
        {
            result.Add(sorted[^1]);
        }
        else
        {
            for (var i = 0; i < picks; i++)
            {
                var index = (int)Math.Round((double)i * (sorted.Count - 1) / (picks - 1), MidpointRounding.AwayFromZero);
                if (!result.Contains(sorted[index]))
                {
                    result.Add(sorted[index]);
                }
            }
        }

        if (needsCover && picks >= 1)
        {
            result.Add(cover);
        }

        return result;
    }

    private static BoxType ToBox(Size inner, int wall)
    {
        var outer = new Size(inner.LengthMm + (2 * wall), inner.WidthMm + (2 * wall), inner.HeightMm + (2 * wall));
        var id = $"{inner.LengthMm}x{inner.WidthMm}x{inner.HeightMm}";
        return new BoxType(id, $"Candidate {id} mm (inner)", inner, outer);
    }
}
