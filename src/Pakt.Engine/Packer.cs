using Pakt.Engine.Packing;

namespace Pakt.Engine;

/// <summary>
/// The engine's packer. It looks for the packing with the lowest total chargeable weight:
/// <list type="number">
/// <item>Every unit that fits no box on its own (too large in its allowed orientations, or too heavy) is set aside
/// as <see cref="UnplacedUnit"/> with its reason.</item>
/// <item>The rest is packed box by box with a beam search: each step tries every box type as the next box, fills it
/// largest unit first with <see cref="BoxFiller"/>, and keeps the few partial packings whose cost so far plus a
/// lower bound for what is left is smallest.</item>
/// <item>Complete packings are ranked by unplaced units, total chargeable weight, number of boxes and fill ratio.</item>
/// </list>
/// The same search runs once per box type to give <see cref="PackResult.Alternatives"/>; the recommendation is the
/// best of the mixed search and those alternatives.
/// Nothing is random, and every tie is broken explicitly, so the same request always gives the same result.
/// </summary>
public sealed class Packer : IPacker
{
    /// <summary>Largest number of units (sum of quantities) one request may hold.</summary>
    public const int MaxUnits = 500;

    /// <summary>Largest value accepted for <see cref="PackOptions.MaxBoxes"/>.</summary>
    public const int MaxBoxesLimit = 20;

    // How many partial packings survive each step of the search. Wider finds more mixes of box types,
    // narrower is faster; the trade-off is measured in docs/gunluk.md.
    private const int DefaultBeamWidth = 4;

    private readonly int _beamWidth;

    public Packer()
        : this(DefaultBeamWidth)
    {
    }

    internal Packer(int beamWidth) => _beamWidth = beamWidth;

    public PackResult Pack(PackRequest request)
    {
        RequestValidator.Validate(request);
        var options = request.Options ?? new PackOptions();
        var units = ExpandUnits(request.Items);

        var alternatives = request.Boxes
            .Select(box => (Box: box, Outcome: Solve(units, [box], request.Carrier, options, _beamWidth)))
            .ToArray();

        // With one box type the mixed search is that type's alternative; no need to run it twice.
        if (alternatives.Length == 1)
        {
            return alternatives[0].Outcome.Result with
            {
                Alternatives = [new PackAlternative(alternatives[0].Box.Id, alternatives[0].Outcome.Result)],
            };
        }

        // The mixed search may miss a packing that uses one box type only; taking the best of both
        // guarantees the recommendation is never worse than any single box type.
        var best = alternatives
            .Select(a => a.Outcome)
            .Prepend(Solve(units, request.Boxes, request.Carrier, options, _beamWidth))
            .Aggregate((a, b) => Outcome.Compare(b, a) < 0 ? b : a);

        return best.Result with
        {
            Alternatives = alternatives.Select(a => new PackAlternative(a.Box.Id, a.Outcome.Result)).ToArray(),
        };
    }

    /// <summary>A finished packing together with the keys it is ranked by.</summary>
    private sealed record Outcome(PackResult Result, Solution Solution, int UnplacedCount)
    {
        /// <summary>Fewer unplaced units, then lower cost, then fewer boxes, then fuller boxes.</summary>
        public static int Compare(Outcome a, Outcome b)
        {
            var c = a.UnplacedCount.CompareTo(b.UnplacedCount);
            return c != 0 ? c : Solution.CompareCost(a.Solution, b.Solution);
        }
    }

    /// <summary>Units of every order line, largest first. This order is the order units are offered to boxes.</summary>
    private static PackUnit[] ExpandUnits(IReadOnlyList<Item> items)
    {
        var units = new List<(Item Item, int ItemIndex, int Unit)>();
        for (var i = 0; i < items.Count; i++)
        {
            for (var u = 1; u <= items[i].Quantity; u++)
            {
                units.Add((items[i], i, u));
            }
        }

        return units
            .OrderByDescending(u => u.Item.Size.VolumeMm3)
            .ThenByDescending(u => Math.Max(u.Item.Size.LengthMm, Math.Max(u.Item.Size.WidthMm, u.Item.Size.HeightMm)))
            .ThenByDescending(u => u.Item.WeightGrams)
            .ThenBy(u => u.ItemIndex)
            .ThenBy(u => u.Unit)
            .Select((u, index) => new PackUnit(index, u.Item, u.ItemIndex, u.Unit, PackUnit.OrientationsOf(u.Item.Size, u.Item.Orientation)))
            .ToArray();
    }

    private static Outcome Solve(PackUnit[] units, IReadOnlyList<BoxType> boxes, CarrierRule carrier, PackOptions options, int beamWidth)
    {
        var unplaced = new List<(PackUnit Unit, string Reason)>();
        var packable = new List<PackUnit>();
        foreach (var unit in units)
        {
            var reason = ReasonIfFitsNowhere(unit, boxes);
            if (reason is null)
            {
                packable.Add(unit);
            }
            else
            {
                unplaced.Add((unit, reason));
            }
        }

        var maxBoxes = options.AllowMultipleBoxes ? options.MaxBoxes : 1;
        var search = new BeamSearch(boxes, carrier, maxBoxes, beamWidth);
        var solution = search.Run(packable);

        var leftoverReason = options.AllowMultipleBoxes
            ? $"No room left within the limit of {maxBoxes} boxes."
            : "Does not fit in the same box as the rest, and multiple boxes are turned off.";
        unplaced.AddRange(solution.Left.Select(u => (u, leftoverReason)));

        var result = new PackResult(
            solution.Boxes.Select(b => b.ToContract(carrier)).ToArray(),
            solution.Cost,
            unplaced
                .OrderBy(u => u.Unit.ItemIndex)
                .ThenBy(u => u.Unit.Unit)
                .Select(u => new UnplacedUnit(u.Unit.Item.Id, u.Unit.Unit, u.Reason))
                .ToArray());
        return new Outcome(result, solution, unplaced.Count);
    }

    private static string? ReasonIfFitsNowhere(PackUnit unit, IReadOnlyList<BoxType> boxes)
    {
        if (boxes.Count == 0)
        {
            return "No boxes were given.";
        }

        var fitsSomewhere = false;
        foreach (var box in boxes)
        {
            if (!unit.FitsInside(box.Inner))
            {
                continue;
            }

            fitsSomewhere = true;
            if (unit.WeightGrams <= Capacity(box))
            {
                return null;
            }
        }

        return fitsSomewhere
            ? "Too heavy for every box it fits in."
            : unit.Item.Orientation == Orientation.KeepUpright
                ? "Does not fit in any box while kept upright."
                : "Does not fit in any box.";
    }

    /// <summary>How much the contents of a box may weigh: the weight limit is for the whole parcel, tare included.</summary>
    internal static long Capacity(BoxType box) =>
        box.MaxWeightGrams is { } max ? (long)max - box.TareWeightGrams : long.MaxValue;

    /// <summary>A box in a (partial) solution, with what went into it.</summary>
    private sealed record Packed(BoxType Box, IReadOnlyList<PlacedUnit> Placed, decimal Chargeable, long ItemsVolumeMm3)
    {
        public static Packed Of(BoxType box, IReadOnlyList<PlacedUnit> placed, CarrierRule carrier)
        {
            var gross = box.TareWeightGrams + placed.Sum(p => p.Unit.WeightGrams);
            return new Packed(box, placed, Desi.Chargeable(box.Outer, gross, carrier), placed.Sum(p => p.Unit.VolumeMm3));
        }

        public PackedBox ToContract(CarrierRule carrier)
        {
            var gross = Box.TareWeightGrams + Placed.Sum(p => p.Unit.WeightGrams);
            return new PackedBox(
                Box.Id,
                Placed.Select(p => new Placement(p.Unit.Item.Id, p.Unit.Unit, p.X, p.Y, p.Z, p.Size)).ToArray(),
                gross,
                Desi.Volumetric(Box.Outer, carrier),
                Chargeable,
                Math.Round((double)ItemsVolumeMm3 / Box.Inner.VolumeMm3, 4));
        }
    }

    private sealed record Solution(IReadOnlyList<Packed> Boxes, IReadOnlyList<PackUnit> Left)
    {
        public decimal Cost { get; } = Boxes.Sum(b => b.Chargeable);

        public long LeftVolumeMm3 { get; } = Left.Sum(u => u.VolumeMm3);

        public long LeftWeightGrams { get; } = Left.Sum(u => (long)u.WeightGrams);

        public double FillRatio { get; } = Boxes.Count == 0
            ? 0
            : (double)Boxes.Sum(b => b.ItemsVolumeMm3) / Boxes.Sum(b => b.Box.Inner.VolumeMm3);

        /// <summary>Box type ids in order: the last tie-breaker, and a key for spotting duplicate states.</summary>
        public string Signature { get; } = string.Join('|', Boxes.Select(b => b.Box.Id));

        /// <summary>Fewer unplaced units, then lower cost, then fewer boxes, then fuller boxes.</summary>
        public static int Compare(Solution a, Solution b)
        {
            var c = a.Left.Count.CompareTo(b.Left.Count);
            return c != 0 ? c : CompareCost(a, b);
        }

        /// <summary>Lower cost, then fewer boxes, then fuller boxes; leftovers are the caller's concern.</summary>
        public static int CompareCost(Solution a, Solution b)
        {
            var c = a.Cost.CompareTo(b.Cost);
            if (c == 0) c = a.Boxes.Count.CompareTo(b.Boxes.Count);
            if (c == 0) c = b.FillRatio.CompareTo(a.FillRatio);
            if (c == 0) c = string.CompareOrdinal(a.Signature, b.Signature);
            return c;
        }
    }

    private sealed class BeamSearch(IReadOnlyList<BoxType> boxes, CarrierRule carrier, int maxBoxes, int beamWidth)
    {
        // Every further box costs at least the desi of the smallest box.
        private readonly decimal _cheapestBox = boxes.Count == 0 ? 0 : boxes.Min(b => Desi.Volumetric(b.Outer, carrier));

        public Solution Run(IReadOnlyList<PackUnit> units)
        {
            var empty = new Solution([], units);
            if (units.Count == 0)
            {
                return empty;
            }

            Solution? best = null;
            var beam = new List<Solution> { empty };

            for (var depth = 1; depth <= maxBoxes && beam.Count > 0; depth++)
            {
                var next = new List<Solution>();
                var seen = new HashSet<string>();

                foreach (var state in beam)
                {
                    foreach (var box in boxes)
                    {
                        var fill = BoxFiller.Fill(box.Inner, Capacity(box), state.Left);
                        if (fill.Placed.Count == 0)
                        {
                            continue;
                        }

                        var child = new Solution([.. state.Boxes, Packed.Of(box, fill.Placed, carrier)], fill.Left);
                        if (child.Left.Count == 0 || depth == maxBoxes)
                        {
                            if (best is null || Solution.Compare(child, best) < 0)
                            {
                                best = child;
                            }

                            continue;
                        }

                        // The same boxes in another order with the same units left over is the same state.
                        var key = string.Join('|', child.Boxes.Select(b => b.Box.Id).Order(StringComparer.Ordinal)) +
                                  "#" + string.Join(',', child.Left.Select(u => u.Index));
                        if (seen.Add(key))
                        {
                            next.Add(child);
                        }
                    }
                }

                beam = next
                    .Where(s => best is null || best.Left.Count > 0 || Estimate(s) < best.Cost)
                    .OrderBy(Estimate)
                    .ThenBy(s => s.Left.Count)
                    .ThenBy(s => s.Signature, StringComparer.Ordinal)
                    .Take(beamWidth)
                    .ToList();
            }

            // With every unit packable on its own and at least one box allowed, the first step always yields a solution.
            return best ?? empty;
        }

        /// <summary>Cost so far plus a lower bound on what the remaining units will cost.</summary>
        private decimal Estimate(Solution s)
        {
            var volume = s.LeftVolumeMm3 / (1000m * carrier.VolumetricDivisor);
            var kilograms = s.LeftWeightGrams / 1000m;
            return s.Cost + Math.Max(_cheapestBox, Math.Max(volume, kilograms));
        }
    }
}
