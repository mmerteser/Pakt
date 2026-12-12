using System.ComponentModel;
using System.Globalization;

using ModelContextProtocol.Server;

using Pakt.Engine;

namespace Pakt.Mcp.Tools;

[McpServerToolType]
public sealed class DesiTools
{
    [McpServerTool(Name = "calculate_desi", Title = "Calculate desi", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Desi (volumetric weight), actual kg and chargeable weight of ONE parcel. " +
        "Desi = L(cm) × W(cm) × H(cm) / divisor; chargeable weight = max(desi, kg). " +
        "Pass the parcel's OUTER size in mm and its gross weight (contents + box) in grams.")]
    public static DesiResult CalculateDesi(
        [Description("Outer length in millimetres (mm). Convert cm × 10.")] int lengthMm,
        [Description("Outer width in millimetres (mm). Convert cm × 10.")] int widthMm,
        [Description("Outer height in millimetres (mm). Convert cm × 10.")] int heightMm,
        [Description("Gross weight in grams (g): contents plus box. Convert kg × 1000.")] int weightG,
        [Description("Desi divisor. Default 3000. Use the value the seller's carrier contract states.")] int divisor = 3000,
        [Description("Rounding of desi and kg: up_to_whole (default), up_to_half or none (two decimals).")] RoundingInput rounding = RoundingInput.UpToWhole)
    {
        var rule = InputMapper.Carrier(divisor, rounding);
        var size = InputMapper.Parcel(lengthMm, widthMm, heightMm, weightG);
        var desi = Desi.Volumetric(size, rule);
        var kg = Desi.Actual(weightG, rule);
        var chargeable = Math.Max(desi, kg);
        var raw = size.VolumeMm3 / (1000m * divisor);
        var working = string.Create(
            CultureInfo.InvariantCulture,
            $"{lengthMm / 10m} × {widthMm / 10m} × {heightMm / 10m} cm / {divisor} = {Math.Round(raw, 3)} → desi {desi}; " +
            $"{weightG} g → {kg} kg; chargeable = max({desi}, {kg}) = {chargeable}");

        return new DesiResult(desi, kg, chargeable, desi >= kg ? ChargedBy.Desi : ChargedBy.Weight, divisor, rounding, working);
    }
}
