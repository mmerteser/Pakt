using System.Diagnostics;

using Pakt.Engine;

namespace Pakt.Planning;

/// <summary>What to plan.</summary>
/// <param name="Orders">The order history.</param>
/// <param name="Candidates">Box sizes the planner may choose from.</param>
/// <param name="BoxCount">How many box sizes to keep in stock (k).</param>
/// <param name="Carrier">Desi divisor and rounding.</param>
/// <param name="CurrentBoxes">The seller's present box set; when given, the plan is compared against it.</param>
/// <param name="PackOptions">Passed to the packer for every order. Default: several boxes of one size are allowed.</param>
public sealed record BoxSetPlanRequest(
    IReadOnlyList<HistoricalOrder> Orders,
    IReadOnlyList<BoxType> Candidates,
    int BoxCount,
    CarrierRule Carrier,
    IReadOnlyList<BoxType>? CurrentBoxes = null,
    PackOptions? PackOptions = null);

/// <summary>Where one order goes under a box set.</summary>
/// <param name="BoxTypeId">The box size used, or null when no size in the set fits the order.</param>
/// <param name="BoxesUsed">How many boxes of that size the order needs.</param>
/// <param name="ChargeableWeight">Total chargeable weight of the order, or 0 when it does not fit.</param>
public sealed record OrderAssignment(
    string OrderId,
    string? BoxTypeId,
    int BoxesUsed,
    decimal ChargeableWeight);

/// <summary>A box set scored over the whole history.</summary>
/// <param name="TotalChargeableWeight">Sum over the orders that fit.</param>
/// <param name="UnfitOrderIds">Orders no size in the set can hold.</param>
public sealed record BoxSetEvaluation(
    IReadOnlyList<BoxType> Boxes,
    IReadOnlyList<OrderAssignment> Assignments,
    decimal TotalChargeableWeight,
    IReadOnlyList<string> UnfitOrderIds);

/// <summary>The recommended set against the current one, counted only over orders both sets can ship.</summary>
public sealed record Savings(
    int ComparableOrders,
    decimal CurrentChargeableWeight,
    decimal RecommendedChargeableWeight,
    decimal Saved,
    decimal SavedPercent);

/// <summary>Numbers about the run itself.</summary>
public sealed record PlannerStats(
    int Orders,
    int Candidates,
    int PackCalls,
    int SwapsApplied,
    TimeSpan Elapsed);

public sealed record BoxSetPlan(
    BoxSetEvaluation Recommended,
    BoxSetEvaluation? Current,
    Savings? Savings,
    PlannerStats Stats);

/// <summary>
/// Picks the k box sizes that minimise the total chargeable weight of an order history.
/// </summary>
/// <remarks>
/// <para>
/// 1. Every order is packed into every candidate size on its own through <see cref="IPacker"/> (several boxes of the
/// same size are allowed by default). This gives a cost table: chargeable weight, or "does not fit".
/// </para>
/// <para>
/// 2. A set is scored by sending each order to its cheapest size in the set. Fewer orders that fit nowhere comes first,
/// then the lower total chargeable weight. Mixing sizes inside one order is not considered.
/// </para>
/// <para>
/// 3. Greedy start: add, k times, the candidate that improves the score most. Then local improvement: swap one chosen
/// size for one unchosen size whenever that improves the score, until no swap does.
/// </para>
/// <para>
/// Candidates are tried in their given order and ties keep the earlier one, so the plan is deterministic as long as
/// the packer is. The packer is called from one thread.
/// </para>
/// </remarks>
public sealed class BoxSetPlanner(IPacker packer)
{
    private const int MaxSwapRounds = 10_000;

    public BoxSetPlan Plan(BoxSetPlanRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Orders.Count == 0)
        {
            throw new ArgumentException("The order history has no orders.", nameof(request));
        }

        if (request.Candidates.Count == 0)
        {
            throw new ArgumentException("There are no candidate boxes to choose from.", nameof(request));
        }

        if (request.BoxCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(request), request.BoxCount, "Box count must be at least 1.");
        }

        var stopwatch = Stopwatch.StartNew();
        var options = request.PackOptions ?? new PackOptions();
        var table = CostTable.Build(packer, request.Orders, request.Candidates, request.Carrier, options);

        var chosen = Greedy(table, Math.Min(request.BoxCount, request.Candidates.Count));
        var swaps = Improve(table, chosen);
        chosen.Sort();

        var recommended = Evaluate(request.Orders, request.Candidates, table, chosen);

        BoxSetEvaluation? current = null;
        Savings? savings = null;
        var packCalls = table.PackCalls;
        if (request.CurrentBoxes is { Count: > 0 } currentBoxes)
        {
            var currentTable = CostTable.Build(packer, request.Orders, currentBoxes, request.Carrier, options);
            packCalls += currentTable.PackCalls;
            current = Evaluate(request.Orders, currentBoxes, currentTable, Enumerable.Range(0, currentBoxes.Count).ToList());
            savings = Compare(current, recommended);
        }

        stopwatch.Stop();
        return new BoxSetPlan(
            recommended,
            current,
            savings,
            new PlannerStats(request.Orders.Count, request.Candidates.Count, packCalls, swaps, stopwatch.Elapsed));
    }

    private static List<int> Greedy(CostTable table, int k)
    {
        var chosen = new List<int>(k);
        for (var step = 0; step < k; step++)
        {
            var bestCandidate = -1;
            var bestScore = Score.Worst;
            for (var c = 0; c < table.CandidateCount; c++)
            {
                if (chosen.Contains(c))
                {
                    continue;
                }

                chosen.Add(c);
                var score = table.Score(chosen);
                chosen.RemoveAt(chosen.Count - 1);
                if (score.IsBetterThan(bestScore))
                {
                    (bestCandidate, bestScore) = (c, score);
                }
            }

            chosen.Add(bestCandidate);
        }

        return chosen;
    }

    private static int Improve(CostTable table, List<int> chosen)
    {
        var swaps = 0;
        var current = table.Score(chosen);
        for (var round = 0; round < MaxSwapRounds; round++)
        {
            var improved = false;
            for (var slot = 0; slot < chosen.Count && !improved; slot++)
            {
                var removed = chosen[slot];
                for (var c = 0; c < table.CandidateCount; c++)
                {
                    if (chosen.Contains(c))
                    {
                        continue;
                    }

                    chosen[slot] = c;
                    var score = table.Score(chosen);
                    if (score.IsBetterThan(current))
                    {
                        current = score;
                        swaps++;
                        improved = true;
                        break;
                    }

                    chosen[slot] = removed;
                }
            }

            if (!improved)
            {
                break;
            }
        }

        return swaps;
    }

    private static BoxSetEvaluation Evaluate(
        IReadOnlyList<HistoricalOrder> orders, IReadOnlyList<BoxType> boxes, CostTable table, List<int> chosen)
    {
        var assignments = new OrderAssignment[orders.Count];
        var unfit = new List<string>();
        var total = 0m;
        for (var o = 0; o < orders.Count; o++)
        {
            var best = table.Cheapest(o, chosen);
            if (best < 0)
            {
                assignments[o] = new OrderAssignment(orders[o].OrderId, null, 0, 0m);
                unfit.Add(orders[o].OrderId);
                continue;
            }

            var cell = table[o, best];
            assignments[o] = new OrderAssignment(orders[o].OrderId, boxes[best].Id, cell.BoxesUsed, cell.Chargeable);
            total += cell.Chargeable;
        }

        return new BoxSetEvaluation(chosen.Select(c => boxes[c]).ToArray(), assignments, total, unfit);
    }

    private static Savings Compare(BoxSetEvaluation current, BoxSetEvaluation recommended)
    {
        int count = 0;
        decimal before = 0m, after = 0m;
        for (var o = 0; o < current.Assignments.Count; o++)
        {
            var c = current.Assignments[o];
            var r = recommended.Assignments[o];
            if (c.BoxTypeId is null || r.BoxTypeId is null)
            {
                continue;
            }

            count++;
            before += c.ChargeableWeight;
            after += r.ChargeableWeight;
        }

        var saved = before - after;
        var percent = before == 0m ? 0m : Math.Round(saved / before * 100m, 1, MidpointRounding.AwayFromZero);
        return new Savings(count, before, after, saved, percent);
    }

    /// <summary>Lexicographic score: fewer unfit orders first, then lower total.</summary>
    private readonly record struct Score(int Unfit, decimal Total)
    {
        public static Score Worst => new(int.MaxValue, decimal.MaxValue);

        public bool IsBetterThan(Score other) =>
            Unfit < other.Unfit || (Unfit == other.Unfit && Total < other.Total);
    }

    private readonly record struct Cell(bool Fits, decimal Chargeable, int BoxesUsed);

    /// <summary>Chargeable weight of every order packed into every candidate size alone.</summary>
    private sealed class CostTable
    {
        private readonly Cell[,] _cells;

        private CostTable(Cell[,] cells, int packCalls)
        {
            _cells = cells;
            PackCalls = packCalls;
        }

        public int CandidateCount => _cells.GetLength(1);

        public int PackCalls { get; }

        public Cell this[int order, int candidate] => _cells[order, candidate];

        public static CostTable Build(
            IPacker packer,
            IReadOnlyList<HistoricalOrder> orders,
            IReadOnlyList<BoxType> candidates,
            CarrierRule carrier,
            PackOptions options)
        {
            var cells = new Cell[orders.Count, candidates.Count];
            var calls = 0;
            for (var o = 0; o < orders.Count; o++)
            {
                for (var c = 0; c < candidates.Count; c++)
                {
                    var result = packer.Pack(new PackRequest(orders[o].Items, [candidates[c]], carrier, options));
                    calls++;
                    cells[o, c] = result.Unplaced.Count == 0 && result.Boxes.Count > 0
                        ? new Cell(true, result.TotalChargeableWeight, result.Boxes.Count)
                        : new Cell(false, 0m, 0);
                }
            }

            return new CostTable(cells, calls);
        }

        /// <summary>The cheapest fitting candidate among <paramref name="chosen"/>, or -1. Ties keep the lower index.</summary>
        public int Cheapest(int order, List<int> chosen)
        {
            var best = -1;
            foreach (var c in chosen)
            {
                var cell = _cells[order, c];
                if (cell.Fits && (best < 0 || cell.Chargeable < _cells[order, best].Chargeable
                    || (cell.Chargeable == _cells[order, best].Chargeable && c < best)))
                {
                    best = c;
                }
            }

            return best;
        }

        public Score Score(List<int> chosen)
        {
            var unfit = 0;
            var total = 0m;
            for (var o = 0; o < _cells.GetLength(0); o++)
            {
                var best = Cheapest(o, chosen);
                if (best < 0)
                {
                    unfit++;
                }
                else
                {
                    total += _cells[o, best].Chargeable;
                }
            }

            return new Score(unfit, total);
        }
    }
}
