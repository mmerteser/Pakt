namespace Pakt.Engine;

// Shared contract between the engine (owned by the Pakt session) and its hosts:
// the WebAssembly bridge, the web app and the MCP server (owned by the Pakt MCP session).
// Extending is fine; breaking a type below needs the orchestrator's OK. See docs/sozlesme.md.
//
// Units: lengths in millimetres, weights in grams. Integers keep the geometry exact.

/// <summary>A rectangular size in millimetres.</summary>
public readonly record struct Size(int LengthMm, int WidthMm, int HeightMm)
{
    public long VolumeMm3 => (long)LengthMm * WidthMm * HeightMm;
}

/// <summary>How an item may be turned when it is placed.</summary>
public enum Orientation
{
    /// <summary>Any of the six axis-aligned rotations.</summary>
    Any,

    /// <summary>Height stays vertical; the item may only turn around the vertical axis ("this side up").</summary>
    KeepUpright,
}

/// <summary>A product line in an order. Quantity units are packed one by one.</summary>
public sealed record Item(
    string Id,
    string Name,
    Size Size,
    int WeightGrams,
    int Quantity = 1,
    Orientation Orientation = Orientation.Any);

/// <summary>
/// A box the seller keeps in stock. Items are packed against <see cref="Inner"/>;
/// the carrier charges desi on <see cref="Outer"/>.
/// </summary>
public sealed record BoxType(
    string Id,
    string Name,
    Size Inner,
    Size Outer,
    int TareWeightGrams = 0,
    int? MaxWeightGrams = null,
    decimal? UnitCost = null);

public enum DesiRounding
{
    /// <summary>Rounded to two decimals, nothing more.</summary>
    None,

    /// <summary>Rounded up to the next 0.5.</summary>
    UpToHalf,

    /// <summary>Rounded up to the next whole number.</summary>
    UpToWhole,
}

/// <summary>
/// How a carrier turns size and weight into a chargeable amount.
/// Desi = L(cm) × W(cm) × H(cm) / <see cref="VolumetricDivisor"/>; the carrier charges the larger of desi and kilograms.
/// Divisor and rounding are configurable on purpose: Pakt does not claim any real carrier's tariff.
/// </summary>
public sealed record CarrierRule(
    string Id,
    string Name,
    int VolumetricDivisor = 3000,
    DesiRounding Rounding = DesiRounding.UpToWhole);

public sealed record PackOptions(
    bool AllowMultipleBoxes = true,
    int MaxBoxes = 5);

public sealed record PackRequest(
    IReadOnlyList<Item> Items,
    IReadOnlyList<BoxType> Boxes,
    CarrierRule Carrier,
    PackOptions? Options = null);

/// <summary>
/// One physical unit inside a box. X, Y, Z are millimetres from the box's inner corner
/// along its length, width and height; <see cref="Size"/> is the unit's size after rotation.
/// </summary>
public sealed record Placement(
    string ItemId,
    int Unit,
    int X,
    int Y,
    int Z,
    Size Size);

public sealed record PackedBox(
    string BoxTypeId,
    IReadOnlyList<Placement> Placements,
    int GrossWeightGrams,
    decimal Desi,
    decimal ChargeableWeight,
    double FillRatio);

/// <summary>A unit that could not be placed in any box, with a short reason in English.</summary>
public sealed record UnplacedUnit(
    string ItemId,
    int Unit,
    string Reason);

public sealed record PackResult(
    IReadOnlyList<PackedBox> Boxes,
    decimal TotalChargeableWeight,
    IReadOnlyList<UnplacedUnit> Unplaced)
{
    /// <summary>
    /// The same order packed into one box type only, for every box type in the request (in request order).
    /// Lets a host compare the recommendation with "the box I usually use" or "the largest box".
    /// Alternatives never carry alternatives of their own.
    /// </summary>
    public IReadOnlyList<PackAlternative> Alternatives { get; init; } = [];
}

/// <summary>The order packed with a single box type (as many boxes of it as the options allow).</summary>
public sealed record PackAlternative(
    string BoxTypeId,
    PackResult Result);

/// <summary>Finds the packing with the lowest total chargeable weight. Must be deterministic.</summary>
public interface IPacker
{
    PackResult Pack(PackRequest request);
}
