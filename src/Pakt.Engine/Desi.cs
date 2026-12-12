namespace Pakt.Engine;

/// <summary>Volumetric (desi) and chargeable weight calculations.</summary>
public static class Desi
{
    /// <summary>Desi of a box with the given outer size: L(cm) × W(cm) × H(cm) / divisor, rounded by the rule.</summary>
    public static decimal Volumetric(Size outer, CarrierRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (rule.VolumetricDivisor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rule), "Volumetric divisor must be positive.");
        }

        // mm³ / 1000 = cm³
        var desi = outer.VolumeMm3 / (1000m * rule.VolumetricDivisor);
        return Round(desi, rule.Rounding);
    }

    /// <summary>Actual weight in kilograms, rounded by the rule.</summary>
    public static decimal Actual(int grossWeightGrams, CarrierRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return Round(grossWeightGrams / 1000m, rule.Rounding);
    }

    /// <summary>What the carrier charges for: the larger of desi and actual kilograms.</summary>
    public static decimal Chargeable(Size outer, int grossWeightGrams, CarrierRule rule) =>
        Math.Max(Volumetric(outer, rule), Actual(grossWeightGrams, rule));

    public static decimal Round(decimal value, DesiRounding rounding) => rounding switch
    {
        DesiRounding.None => Math.Round(value, 2, MidpointRounding.AwayFromZero),
        DesiRounding.UpToHalf => Math.Ceiling(value * 2m) / 2m,
        DesiRounding.UpToWhole => Math.Ceiling(value),
        _ => throw new ArgumentOutOfRangeException(nameof(rounding), rounding, null),
    };
}
