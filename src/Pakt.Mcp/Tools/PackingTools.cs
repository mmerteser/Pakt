using System.ComponentModel;

using ModelContextProtocol;
using ModelContextProtocol.Server;

using Pakt.Engine;

namespace Pakt.Mcp.Tools;

[McpServerToolType]
public sealed class PackingTools(IPacker packer)
{
    /// <summary>The engine's limit on boxes per order.</summary>
    internal const int MaxBoxes = 20;

    private const string ItemsDescription =
        "Product lines of the order. Sizes in mm (cm × 10), weightG is ONE unit's weight in grams (kg × 1000).";

    private const string BoxesDescription =
        "The seller's box sizes. Inner sizes in mm are required; outer sizes (mm) are used for desi and default to the inner size. " +
        "Omit to use Pakt's sample sizes (resource pakt://boxes/samples); results then say boxSource = samples.";

    [McpServerTool(Name = "pack_order", Title = "Pack an order", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Finds the box, or combination of boxes, with the lowest total chargeable weight (max of desi and kg) for one order, " +
        "choosing from the given box sizes. Returns each box's contents, desi, kg and fill; units that fit nowhere are listed with a reason. " +
        "Use compare_boxes instead to see every size side by side.")]
    public PackOrderResult PackOrder(
        [Description(ItemsDescription)] IReadOnlyList<ItemInput> items,
        [Description(BoxesDescription)] IReadOnlyList<BoxInput>? boxes = null,
        [Description("Desi divisor. Default 3000.")] int divisor = 3000,
        [Description("Rounding of desi and kg: up_to_whole (default), up_to_half or none.")] RoundingInput rounding = RoundingInput.UpToWhole,
        [Description("Allow splitting the order over several boxes. Default true.")] bool allowMultipleBoxes = true,
        [Description("Most boxes to use when splitting, 1 to 20. Default 5.")] int maxBoxes = 5,
        [Description("Include each unit's x/y/z position (mm) inside its box. Default false; turn on only for drawing or loading instructions.")]
        bool includePlacements = false)
    {
        var request = BuildRequest(items, boxes, divisor, rounding, allowMultipleBoxes, maxBoxes, out var source, out var notes);
        var result = Pack(request);
        var byId = request.Boxes.ToDictionary(static b => b.Id);

        return new PackOrderResult(
            source,
            result.TotalChargeableWeight,
            result.Boxes.Count,
            result.Boxes.Select(b => Describe(b, byId[b.BoxTypeId], request.Carrier, includePlacements)).ToArray(),
            result.Unplaced.Select(static u => new UnplacedResult(u.ItemId, u.Unit, u.Reason)).ToArray(),
            notes);
    }

    [McpServerTool(Name = "compare_boxes", Title = "Compare boxes", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Packs one order into each box size on its own and ranks the sizes by total chargeable weight, " +
        "with each size's difference from the best. Also reports the result when sizes may be mixed. " +
        "Use this to answer \"which box is cheapest and by how much?\".")]
    public CompareBoxesResult CompareBoxes(
        [Description(ItemsDescription)] IReadOnlyList<ItemInput> items,
        [Description(BoxesDescription)] IReadOnlyList<BoxInput>? boxes = null,
        [Description("Desi divisor. Default 3000.")] int divisor = 3000,
        [Description("Rounding of desi and kg: up_to_whole (default), up_to_half or none.")] RoundingInput rounding = RoundingInput.UpToWhole,
        [Description("Allow several boxes of the same size when one is not enough. Default true.")] bool allowMultipleBoxes = true,
        [Description("Most boxes per size, 1 to 20. Default 5.")] int maxBoxes = 5)
    {
        var request = BuildRequest(items, boxes, divisor, rounding, allowMultipleBoxes, maxBoxes, out var source, out var notes);

        var single = request.Boxes
            .Select((box, index) => (box, index, result: Pack(request with { Boxes = [box] })))
            .ToArray();

        var ranked = single
            .OrderByDescending(static r => r.result.Unplaced.Count == 0)
            .ThenBy(static r => r.result.Unplaced.Count)
            .ThenBy(static r => r.result.TotalChargeableWeight)
            .ThenBy(static r => r.result.Boxes.Count)
            .ThenByDescending(static r => AverageFill(r.result))
            .ThenBy(static r => r.index)
            .ToArray();

        var best = ranked.FirstOrDefault(static r => r.result.Unplaced.Count == 0);
        decimal? bestTotal = best.box is null ? null : best.result.TotalChargeableWeight;

        var rows = ranked.Select((r, i) =>
        {
            var fits = r.result.Unplaced.Count == 0;
            return new BoxComparisonRow(
                i + 1,
                r.box.Id,
                r.box.Name,
                InputMapper.Format(r.box.Inner),
                InputMapper.Format(r.box.Outer),
                fits,
                r.result.Boxes.Count,
                r.result.TotalChargeableWeight,
                fits ? r.result.TotalChargeableWeight - bestTotal : null,
                Desi.Volumetric(r.box.Outer, request.Carrier),
                Math.Round(AverageFill(r.result) * 100, 1),
                r.result.Unplaced.Count);
        }).ToArray();

        var mixed = Pack(request);
        var mixedRow = new MixedPacking(
            mixed.TotalChargeableWeight,
            mixed.Boxes.Select(static b => b.BoxTypeId).ToArray(),
            mixed.Unplaced.Count,
            mixed.Unplaced.Count == 0 && bestTotal is { } t ? mixed.TotalChargeableWeight - t : null);

        if (best.box is null)
        {
            notes.Add("No single box size holds the whole order; see unplacedUnits per row and the mixed result.");
        }

        return new CompareBoxesResult(source, best.box?.Id, rows, mixedRow, notes);
    }

    private static PackRequest BuildRequest(
        IReadOnlyList<ItemInput> items,
        IReadOnlyList<BoxInput>? boxes,
        int divisor,
        RoundingInput rounding,
        bool allowMultipleBoxes,
        int maxBoxes,
        out BoxSource source,
        out List<string> notes)
    {
        notes = [];
        var carrier = InputMapper.Carrier(divisor, rounding);
        var engineItems = InputMapper.Items(items);
        if (maxBoxes is < 1 or > MaxBoxes)
        {
            throw new McpException($"maxBoxes is {maxBoxes} but must be between 1 and {MaxBoxes}.");
        }

        IReadOnlyList<BoxType> engineBoxes;
        if (boxes is null || boxes.Count == 0)
        {
            source = BoxSource.Samples;
            engineBoxes = InputMapper.Boxes(SampleBoxes.All);
            notes.Add("No boxes were given, so Pakt's sample sizes were used. They are examples, not the seller's boxes.");
        }
        else
        {
            source = BoxSource.Given;
            engineBoxes = InputMapper.Boxes(boxes);
            for (var i = 0; i < boxes.Count; i++)
            {
                if (boxes[i].OuterLengthMm is null)
                {
                    notes.Add($"{engineBoxes[i].Id}: no outer size given, so desi uses the inner size and may be slightly low.");
                }
            }
        }

        return new PackRequest(engineItems, engineBoxes, carrier, new PackOptions(allowMultipleBoxes, maxBoxes));
    }

    /// <summary>The engine rejects malformed requests with <see cref="ArgumentException"/>; its message is safe to show.</summary>
    private PackResult Pack(PackRequest request)
    {
        try
        {
            return packer.Pack(request);
        }
        catch (ArgumentException ex)
        {
            throw new McpException(ex.Message);
        }
    }

    private static PackedBoxResult Describe(PackedBox packed, BoxType type, CarrierRule carrier, bool includePlacements)
    {
        var kg = Desi.Actual(packed.GrossWeightGrams, carrier);
        var contents = packed.Placements
            .GroupBy(static p => p.ItemId)
            .Select(static g => new BoxContent(g.Key, g.Count()))
            .ToArray();
        var placements = includePlacements
            ? packed.Placements
                .Select(static p => new PlacementResult(p.ItemId, p.Unit, p.X, p.Y, p.Z, p.Size.LengthMm, p.Size.WidthMm, p.Size.HeightMm))
                .ToArray()
            : null;

        return new PackedBoxResult(
            type.Id,
            type.Name,
            InputMapper.Format(type.Inner),
            InputMapper.Format(type.Outer),
            contents,
            packed.GrossWeightGrams,
            packed.Desi,
            kg,
            packed.ChargeableWeight,
            packed.Desi >= kg ? ChargedBy.Desi : ChargedBy.Weight,
            Math.Round(packed.FillRatio * 100, 1),
            placements);
    }

    private static double AverageFill(PackResult result) =>
        result.Boxes.Count == 0 ? 0 : result.Boxes.Average(static b => b.FillRatio);
}
