using System.ComponentModel;

namespace Pakt.Mcp;

// Tool inputs as the model sees them. Every size is millimetres and every weight grams, and the descriptions
// say how to convert, because users talk in cm and kg.

/// <summary>A product line in an order.</summary>
public sealed record ItemInput
{
    [Description("Optional id for this product line, echoed back in results. Defaults to the name when it is unique, else \"item-1\", \"item-2\", ... by position.")]
    public string? Id { get; init; }

    [Description("Optional product name for readability.")]
    public string? Name { get; init; }

    [Description("Length of one unit in millimetres (mm). Convert centimetres by multiplying by 10 (12.5 cm = 125 mm).")]
    public required int LengthMm { get; init; }

    [Description("Width of one unit in millimetres (mm). Convert centimetres by multiplying by 10.")]
    public required int WidthMm { get; init; }

    [Description("Height of one unit in millimetres (mm). Convert centimetres by multiplying by 10.")]
    public required int HeightMm { get; init; }

    [Description("Weight of ONE unit in grams (g). Convert kilograms by multiplying by 1000 (1.2 kg = 1200 g).")]
    public required int WeightG { get; init; }

    [Description("Number of identical units. Default 1.")]
    public int Quantity { get; init; } = 1;

    [Description("True if the unit must stay upright (\"this side up\"): it may only turn around its vertical axis. Default false.")]
    public bool KeepUpright { get; init; }
}

/// <summary>A box size the seller has.</summary>
public sealed record BoxInput
{
    [Description("Optional id for this box, echoed back in results. Defaults to the name when it is unique, else \"box-1\", \"box-2\", ... by position.")]
    public string? Id { get; init; }

    [Description("Optional box name for readability.")]
    public string? Name { get; init; }

    [Description("Inner length in millimetres (mm): the space available for items. Convert cm × 10.")]
    public required int InnerLengthMm { get; init; }

    [Description("Inner width in millimetres (mm). Convert cm × 10.")]
    public required int InnerWidthMm { get; init; }

    [Description("Inner height in millimetres (mm). Convert cm × 10.")]
    public required int InnerHeightMm { get; init; }

    [Description("Outer length in millimetres (mm), used for desi. Omit all three outer sizes if unknown; the inner size is then used and desi may come out slightly low.")]
    public int? OuterLengthMm { get; init; }

    [Description("Outer width in millimetres (mm), used for desi. Give all three outer sizes or none.")]
    public int? OuterWidthMm { get; init; }

    [Description("Outer height in millimetres (mm), used for desi. Give all three outer sizes or none.")]
    public int? OuterHeightMm { get; init; }

    [Description("Empty box weight in grams (g), added to the gross weight. Default 0.")]
    public int TareWeightG { get; init; }

    [Description("Optional maximum gross weight the box may carry, in grams (g).")]
    public int? MaxWeightG { get; init; }
}

/// <summary>How desi is rounded. Mirrors <see cref="Pakt.Engine.DesiRounding"/> with names a model reads easily.</summary>
public enum RoundingInput
{
    /// <summary>Round up to the next whole number (the default).</summary>
    UpToWhole,

    /// <summary>Round up to the next 0.5.</summary>
    UpToHalf,

    /// <summary>Only round to two decimals.</summary>
    None,
}
