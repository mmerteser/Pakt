using System.Reflection;

namespace Pakt.Mcp;

internal static class ServerInfo
{
    public static string Version { get; } =
        typeof(ServerInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            .Split('+')[0] ?? "0.0.0";

    /// <summary>Sent to the client at initialisation; tells the model how the tools fit together.</summary>
    public const string Instructions =
        """
        Pakt packs order items into shipping boxes and reports the chargeable weight: the larger of desi
        (outer L × W × H in cm / divisor, default divisor 3000, rounded up to a whole number) and gross kg.
        All sizes are integer millimetres (mm) and all weights integer grams (g): convert cm × 10 → mm, kg × 1000 → g.
        - calculate_desi: one parcel's desi, kg and chargeable weight.
        - pack_order: the best box (or boxes) for one order out of the seller's boxes.
        - compare_boxes: every box size side by side for one order, with the difference from the best.
        - recommend_box_set: from an order history, the k box sizes to stock and the saving against the current set.
        If the seller has not given box sizes, pack_order and compare_boxes fall back to sample boxes; say they are samples.
        Pakt does not know any real carrier's tariff; the divisor and rounding are the seller's settings.
        """;
}
