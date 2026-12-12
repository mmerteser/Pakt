namespace Pakt.Engine.Packing;

/// <summary>A unit placed inside a box during a fill.</summary>
internal readonly record struct PlacedUnit(PackUnit Unit, int X, int Y, int Z, Size Size);

/// <summary>What one box took from a list of units, and what it left behind.</summary>
internal sealed record FillResult(IReadOnlyList<PlacedUnit> Placed, IReadOnlyList<PackUnit> Left);

/// <summary>
/// Fills a single box with an extreme-point heuristic (after Crainic, Perboli and Tadei, 2008).
/// Units are tried in the given order. Each one goes to the free extreme point and allowed orientation that
/// keeps its top lowest (ties: lowest, backmost, leftmost point), where it fits without overlapping, without
/// crossing the walls and with enough of its base resting on the floor or on other units. Placing a unit opens new extreme points
/// at its three far corners, each also projected back onto the nearest surface.
/// </summary>
internal sealed class BoxFiller
{
    // A unit off the floor needs at least 3/5 of its base on top of other units: nothing floats in the 3D view.
    private const int SupportNumerator = 3;
    private const int SupportDenominator = 5;

    private readonly Size _inner;
    private readonly List<Cuboid> _placed = [];
    private readonly List<Point> _points = [new(0, 0, 0)];
    private readonly HashSet<Point> _pointSet = [new(0, 0, 0)];

    private BoxFiller(Size inner) => _inner = inner;

    /// <param name="inner">Inner size of the box.</param>
    /// <param name="capacityGrams">How much the contents may weigh (weight limit minus tare).</param>
    /// <param name="units">Units in the order they should be tried.</param>
    public static FillResult Fill(Size inner, long capacityGrams, IReadOnlyList<PackUnit> units)
    {
        var filler = new BoxFiller(inner);
        var placed = new List<PlacedUnit>();
        var left = new List<PackUnit>();

        // Units of the same order line are identical, so once one is refused the rest of its line is
        // refused too without another search. This keeps large quantities cheap.
        var refusedItems = new HashSet<int>();
        var freeVolume = inner.VolumeMm3;
        var freeWeight = capacityGrams;

        foreach (var unit in units)
        {
            if (refusedItems.Contains(unit.ItemIndex) || unit.VolumeMm3 > freeVolume || unit.WeightGrams > freeWeight)
            {
                refusedItems.Add(unit.ItemIndex);
                left.Add(unit);
                continue;
            }

            if (filler.TryPlace(unit, out var placement))
            {
                placed.Add(placement);
                freeVolume -= unit.VolumeMm3;
                freeWeight -= unit.WeightGrams;
            }
            else
            {
                refusedItems.Add(unit.ItemIndex);
                left.Add(unit);
            }
        }

        return new FillResult(placed, left);
    }

    private bool TryPlace(PackUnit unit, out PlacedUnit placement)
    {
        // Among all free points and orientations, take the placement whose top stays lowest, then the lowest,
        // backmost, leftmost one. A notebook lies flat on the stack instead of standing on its edge in a gap.
        // Points are sorted by height, so once a point is at or above the best top nothing later can beat it.
        Cuboid? best = null;
        var bestSize = default(Size);
        foreach (var p in _points)
        {
            if (best is { } b && p.Z >= b.Z2)
            {
                break;
            }

            foreach (var o in unit.Orientations)
            {
                var candidate = new Cuboid(p.X, p.Y, p.Z, p.X + o.LengthMm, p.Y + o.WidthMm, p.Z + o.HeightMm);
                if (candidate.X2 > _inner.LengthMm || candidate.Y2 > _inner.WidthMm || candidate.Z2 > _inner.HeightMm)
                {
                    continue;
                }

                if (best is { } current && candidate.Z2 >= current.Z2)
                {
                    continue;
                }

                if (Overlaps(candidate) || !IsSupported(candidate))
                {
                    continue;
                }

                best = candidate;
                bestSize = o;
            }
        }

        if (best is { } chosen)
        {
            Commit(chosen);
            placement = new PlacedUnit(unit, chosen.X1, chosen.Y1, chosen.Z1, bestSize);
            return true;
        }

        placement = default;
        return false;
    }

    private bool Overlaps(in Cuboid c)
    {
        foreach (var other in _placed)
        {
            if (c.X1 < other.X2 && other.X1 < c.X2 &&
                c.Y1 < other.Y2 && other.Y1 < c.Y2 &&
                c.Z1 < other.Z2 && other.Z1 < c.Z2)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsSupported(in Cuboid c)
    {
        if (c.Z1 == 0)
        {
            return true;
        }

        // Units never overlap, so the tops they offer at this height never overlap either: areas add up.
        long supported = 0;
        foreach (var other in _placed)
        {
            if (other.Z2 != c.Z1)
            {
                continue;
            }

            long dx = Math.Min(c.X2, other.X2) - Math.Max(c.X1, other.X1);
            long dy = Math.Min(c.Y2, other.Y2) - Math.Max(c.Y1, other.Y1);
            if (dx > 0 && dy > 0)
            {
                supported += dx * dy;
            }
        }

        long baseArea = (long)(c.X2 - c.X1) * (c.Y2 - c.Y1);
        return supported * SupportDenominator >= baseArea * SupportNumerator;
    }

    private void Commit(Cuboid c)
    {
        _placed.Add(c);

        // Points now covered by the new unit can never take another one.
        _points.RemoveAll(p => c.Contains(p) && _pointSet.Remove(p));

        AddPoint(new Point(c.X2, c.Y1, c.Z1));
        AddPoint(ProjectY(new Point(c.X2, c.Y1, c.Z1)));
        AddPoint(ProjectZ(new Point(c.X2, c.Y1, c.Z1)));

        AddPoint(new Point(c.X1, c.Y2, c.Z1));
        AddPoint(ProjectX(new Point(c.X1, c.Y2, c.Z1)));
        AddPoint(ProjectZ(new Point(c.X1, c.Y2, c.Z1)));

        AddPoint(new Point(c.X1, c.Y1, c.Z2));
        AddPoint(ProjectX(new Point(c.X1, c.Y1, c.Z2)));
        AddPoint(ProjectY(new Point(c.X1, c.Y1, c.Z2)));

        // Bottom first, then back, then left: units settle low and against the walls.
        _points.Sort(static (a, b) =>
            a.Z != b.Z ? a.Z.CompareTo(b.Z) :
            a.Y != b.Y ? a.Y.CompareTo(b.Y) :
            a.X.CompareTo(b.X));
    }

    private void AddPoint(Point p)
    {
        if (p.X >= _inner.LengthMm || p.Y >= _inner.WidthMm || p.Z >= _inner.HeightMm)
        {
            return;
        }

        foreach (var c in _placed)
        {
            if (c.Contains(p))
            {
                return;
            }
        }

        if (_pointSet.Add(p))
        {
            _points.Add(p);
        }
    }

    // Each projection slides a point towards the origin along one axis until it meets a wall or a unit face.
    private Point ProjectX(Point p)
    {
        var x = 0;
        foreach (var c in _placed)
        {
            if (c.X2 <= p.X && c.X2 > x && p.Y >= c.Y1 && p.Y < c.Y2 && p.Z >= c.Z1 && p.Z < c.Z2)
            {
                x = c.X2;
            }
        }

        return p with { X = x };
    }

    private Point ProjectY(Point p)
    {
        var y = 0;
        foreach (var c in _placed)
        {
            if (c.Y2 <= p.Y && c.Y2 > y && p.X >= c.X1 && p.X < c.X2 && p.Z >= c.Z1 && p.Z < c.Z2)
            {
                y = c.Y2;
            }
        }

        return p with { Y = y };
    }

    private Point ProjectZ(Point p)
    {
        var z = 0;
        foreach (var c in _placed)
        {
            if (c.Z2 <= p.Z && c.Z2 > z && p.X >= c.X1 && p.X < c.X2 && p.Y >= c.Y1 && p.Y < c.Y2)
            {
                z = c.Z2;
            }
        }

        return p with { Z = z };
    }

    private readonly record struct Point(int X, int Y, int Z);

    /// <summary>Half-open box [X1, X2) × [Y1, Y2) × [Z1, Z2).</summary>
    private readonly record struct Cuboid(int X1, int Y1, int Z1, int X2, int Y2, int Z2)
    {
        public bool Contains(Point p) =>
            p.X >= X1 && p.X < X2 && p.Y >= Y1 && p.Y < Y2 && p.Z >= Z1 && p.Z < Z2;
    }
}
