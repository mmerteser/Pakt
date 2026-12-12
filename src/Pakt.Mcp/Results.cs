using System.ComponentModel;

namespace Pakt.Mcp;

// Tool outputs. Sent as structured content (with an output schema) and as JSON text for clients that only read text.

/// <summary>Whether desi or actual weight decided the chargeable weight.</summary>
public enum ChargedBy
{
    Desi,
    Weight,
}

/// <summary>Where the boxes in a result came from.</summary>
public enum BoxSource
{
    /// <summary>Boxes given in the call.</summary>
    Given,

    /// <summary>Pakt's sample sizes, because no boxes were given.</summary>
    Samples,
}

public sealed record DesiResult(
    [property: Description("Volumetric weight: L(cm) × W(cm) × H(cm) / divisor, rounded by the rule.")] decimal Desi,
    [property: Description("Actual weight in kg, rounded by the same rule.")] decimal ActualKg,
    [property: Description("What is charged: the larger of desi and actual kg.")] decimal ChargeableWeight,
    ChargedBy ChargedBy,
    int Divisor,
    RoundingInput Rounding,
    [property: Description("The calculation written out.")] string Working);

public sealed record PlacementResult(
    string ItemId,
    [property: Description("1-based unit number within the product line.")] int Unit,
    [property: Description("Millimetres from the box's inner corner along its length.")] int XMm,
    [property: Description("Millimetres from the inner corner along the width.")] int YMm,
    [property: Description("Millimetres from the inner corner along the height (0 = floor).")] int ZMm,
    [property: Description("Unit size after rotation, mm.")] int LengthMm,
    int WidthMm,
    int HeightMm);

public sealed record BoxContent(string ItemId, int Units);

public sealed record PackedBoxResult(
    string BoxId,
    string BoxName,
    [property: Description("Inner size, mm.")] string Inner,
    [property: Description("Outer size used for desi, mm.")] string Outer,
    IReadOnlyList<BoxContent> Contents,
    [property: Description("Items plus box tare, grams.")] int GrossWeightG,
    decimal Desi,
    decimal ActualKg,
    decimal ChargeableWeight,
    ChargedBy ChargedBy,
    [property: Description("Share of the inner volume taken by items, percent.")] double FillPercent,
    [property: Description("Only when includePlacements is true.")] IReadOnlyList<PlacementResult>? Placements);

public sealed record UnplacedResult(string ItemId, int Unit, string Reason);

public sealed record PackOrderResult(
    BoxSource BoxSource,
    [property: Description("Sum over all boxes; what the order costs in chargeable weight.")] decimal TotalChargeableWeight,
    int BoxCount,
    IReadOnlyList<PackedBoxResult> Boxes,
    [property: Description("Units that fit in no box, with the reason. Empty when everything was packed.")] IReadOnlyList<UnplacedResult> Unplaced,
    IReadOnlyList<string> Notes);

public sealed record BoxComparisonRow(
    [property: Description("1 = best. Boxes that hold the whole order rank before those that do not.")] int Rank,
    string BoxId,
    string BoxName,
    string Inner,
    string Outer,
    [property: Description("True if every unit fits using only this box size.")] bool FitsAll,
    [property: Description("How many boxes of this size the order needs.")] int BoxesUsed,
    decimal TotalChargeableWeight,
    [property: Description("Chargeable weight minus the best box's; null when this box cannot hold the order.")] decimal? DifferenceFromBest,
    [property: Description("Desi of one empty box of this size.")] decimal DesiPerBox,
    double AverageFillPercent,
    int UnplacedUnits);

public sealed record MixedPacking(
    [property: Description("Total chargeable weight when the packer may mix all given sizes.")] decimal TotalChargeableWeight,
    IReadOnlyList<string> BoxIds,
    int UnplacedUnits,
    [property: Description("Against the best single size; negative means mixing is cheaper.")] decimal? DifferenceFromBest);

public sealed record CompareBoxesResult(
    BoxSource BoxSource,
    [property: Description("Id of the cheapest size that holds the whole order; null if none does.")] string? BestBoxId,
    IReadOnlyList<BoxComparisonRow> Rows,
    MixedPacking Mixed,
    IReadOnlyList<string> Notes);

public sealed record SelectedBox(
    string BoxId,
    string Inner,
    string Outer,
    [property: Description("Orders sent to this size.")] int Orders,
    decimal ChargeableWeight);

public sealed record SetSummary(
    [property: Description("Sum over the orders that fit.")] decimal TotalChargeableWeight,
    int OrdersThatFit,
    [property: Description("Orders that no size in the set can hold.")] IReadOnlyList<string> UnfitOrderIds,
    IReadOnlyList<SelectedBox> Boxes);

public sealed record SavingsResult(
    [property: Description("Orders that both the current and the recommended set can ship; the comparison uses only these.")] int ComparableOrders,
    decimal CurrentChargeableWeight,
    decimal RecommendedChargeableWeight,
    decimal Saved,
    decimal SavedPercent);

public sealed record OrderLine(string OrderId, string? BoxId, int BoxesUsed, decimal ChargeableWeight);

public sealed record RecommendBoxSetResult(
    int Orders,
    int Candidates,
    [property: Description("\"given\" if candidateBoxes were passed, \"generated\" if Pakt derived them from the orders.")] string CandidateSource,
    SetSummary Recommended,
    [property: Description("Only when currentBoxes were given.")] SetSummary? Current,
    SavingsResult? Savings,
    [property: Description("For each recommended box id, the orders that go into it.")] IReadOnlyDictionary<string, IReadOnlyList<string>> OrdersByBox,
    [property: Description("Per-order detail; only when includeOrderDetails is true.")] IReadOnlyList<OrderLine>? OrderDetails,
    [property: Description("Packer calls and planning time in milliseconds.")] int PackCalls,
    long ElapsedMs,
    IReadOnlyList<string> Notes);
