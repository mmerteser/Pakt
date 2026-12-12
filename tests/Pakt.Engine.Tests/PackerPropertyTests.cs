using System.Text.Json;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace Pakt.Engine.Tests;

/// <summary>Random orders and box sets; the invariants must hold for every one of them.</summary>
public class PackerPropertyTests
{
    private const int Runs = 300;

    private static readonly IPacker Packer = new Packer();

    [Property(Arbitrary = [typeof(RequestGenerators)], MaxTest = Runs)]
    public void Every_packing_respects_the_invariants(PackRequest request) =>
        Invariants.Check(request, Packer.Pack(request));

    [Property(Arbitrary = [typeof(RequestGenerators)], MaxTest = Runs / 3)]
    public void Packing_is_deterministic(PackRequest request)
    {
        var first = JsonSerializer.Serialize(Packer.Pack(request));
        var second = JsonSerializer.Serialize(Packer.Pack(request));

        Assert.Equal(first, second);
    }

    [Property(Arbitrary = [typeof(RequestGenerators)], MaxTest = Runs)]
    public void Recommendation_is_never_worse_than_a_single_box_type(PackRequest request)
    {
        var result = Packer.Pack(request);

        foreach (var alternative in result.Alternatives)
        {
            var other = alternative.Result;
            Assert.True(
                result.Unplaced.Count < other.Unplaced.Count ||
                (result.Unplaced.Count == other.Unplaced.Count && result.TotalChargeableWeight <= other.TotalChargeableWeight),
                $"{alternative.BoxTypeId} alone beats the recommendation");
        }
    }

    [Property(Arbitrary = [typeof(RequestGenerators)], MaxTest = Runs)]
    public void A_unit_is_unplaced_only_for_a_stated_reason(PackRequest request)
    {
        var result = Packer.Pack(request);
        string[] reasons =
        [
            "Does not fit in any box.",
            "Does not fit in any box while kept upright.",
            "Too heavy for every box it fits in.",
            "No boxes were given.",
        ];

        foreach (var unit in result.Unplaced)
        {
            Assert.True(
                reasons.Contains(unit.Reason) || unit.Reason.StartsWith("No room left within the limit of", StringComparison.Ordinal) ||
                unit.Reason.StartsWith("Does not fit in the same box as the rest", StringComparison.Ordinal),
                unit.Reason);
        }
    }
}

public static class RequestGenerators
{
    public static Arbitrary<PackRequest> Requests() => Request.ToArbitrary();

    private static readonly Gen<Size> ItemSize =
        from l in Gen.Choose(20, 450)
        from w in Gen.Choose(20, 450)
        from h in Gen.Choose(20, 450)
        select new Size(l, w, h);

    private static Gen<Item> ItemGen(int index) =>
        from size in ItemSize
        from weight in Gen.Choose(0, 6000)
        from quantity in Gen.Choose(0, 6)
        from upright in Gen.Elements(Orientation.Any, Orientation.Any, Orientation.KeepUpright)
        select new Item($"item-{index}", $"Item {index}", size, weight, quantity, upright);

    private static Gen<BoxType> BoxGen(int index) =>
        from l in Gen.Choose(100, 700)
        from w in Gen.Choose(100, 600)
        from h in Gen.Choose(60, 500)
        from wall in Gen.Choose(0, 15)
        from tare in Gen.Choose(0, 600)
        from limit in Gen.Elements<int?>(null, null, 3000, 10000, 30000)
        select new BoxType(
            $"box-{index}",
            $"Box {index}",
            new Size(l, w, h),
            new Size(l + 2 * wall, w + 2 * wall, h + 2 * wall),
            tare,
            limit is { } max ? max + tare : null);

    private static Gen<T[]> Sequence<T>(int count, Func<int, Gen<T>> make) =>
        count == 0
            ? Gen.Constant(Array.Empty<T>())
            : from head in Sequence(count - 1, make)
              from last in make(count - 1)
              select (T[])[.. head, last];

    private static readonly Gen<PackRequest> Request =
        from itemCount in Gen.Choose(0, 7)
        from items in Sequence(itemCount, ItemGen)
        from boxCount in Gen.Choose(1, 6)
        from boxes in Sequence(boxCount, BoxGen)
        from divisor in Gen.Elements(3000, 4000, 5000)
        from rounding in Gen.Elements(DesiRounding.None, DesiRounding.UpToHalf, DesiRounding.UpToWhole)
        from multiple in Gen.Elements(true, true, false)
        from maxBoxes in Gen.Choose(1, 6)
        select new PackRequest(
            items,
            boxes,
            new CarrierRule("rule", "Rule", divisor, rounding),
            new PackOptions(multiple, maxBoxes));
}
