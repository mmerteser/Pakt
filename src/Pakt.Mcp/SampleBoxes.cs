namespace Pakt.Mcp;

/// <summary>
/// Example box sizes for when the seller has not given any. They are round numbers chosen to span small to large
/// parcels, not any manufacturer's catalogue; outer = inner + 5 mm wall on every side; tare unknown, so 0.
/// </summary>
internal static class SampleBoxes
{
    private const int WallMm = 5;

    public static IReadOnlyList<BoxInput> All { get; } =
    [
        Box("sample-xs", 200, 150, 100),
        Box("sample-s", 250, 200, 150),
        Box("sample-m", 300, 200, 200),
        Box("sample-l", 350, 250, 200),
        Box("sample-xl", 400, 300, 250),
        Box("sample-xxl", 500, 400, 300),
    ];

    private static BoxInput Box(string id, int l, int w, int h) => new()
    {
        Id = id,
        Name = Texts.SampleBoxName(id["sample-".Length..].ToUpperInvariant()),
        InnerLengthMm = l,
        InnerWidthMm = w,
        InnerHeightMm = h,
        OuterLengthMm = l + (2 * WallMm),
        OuterWidthMm = w + (2 * WallMm),
        OuterHeightMm = h + (2 * WallMm),
    };
}
