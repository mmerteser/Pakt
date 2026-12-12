using Pakt.Engine;

namespace Pakt.Engine.Tests;

public class DesiTests
{
    private static readonly CarrierRule Standard = new("standard", "Standard", 3000, DesiRounding.UpToWhole);

    [Fact]
    public void Volumetric_uses_centimetres_over_divisor()
    {
        // 30 × 20 × 15 cm = 9000 cm³ → 9000 / 3000 = 3 desi
        var desi = Desi.Volumetric(new Size(300, 200, 150), Standard);

        Assert.Equal(3m, desi);
    }

    [Theory]
    [InlineData(DesiRounding.UpToWhole, "3")]
    [InlineData(DesiRounding.UpToHalf, "2.5")]
    [InlineData(DesiRounding.None, "2.4")]
    public void Volumetric_rounds_by_rule(DesiRounding rounding, string expected)
    {
        // 20 × 20 × 18 cm = 7200 cm³ → 7200 / 3000 = 2.4
        var rule = Standard with { Rounding = rounding };

        var desi = Desi.Volumetric(new Size(200, 200, 180), rule);

        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), desi);
    }

    [Fact]
    public void Volumetric_none_rounding_keeps_two_decimals()
    {
        // 20 × 20 × 20 cm = 8000 cm³ → 2.666… → 2.67
        var rule = Standard with { Rounding = DesiRounding.None };

        Assert.Equal(2.67m, Desi.Volumetric(new Size(200, 200, 200), rule));
    }

    [Fact]
    public void Chargeable_takes_the_larger_of_desi_and_kilograms()
    {
        var smallButHeavy = Desi.Chargeable(new Size(100, 100, 100), grossWeightGrams: 4200, Standard);
        var largeButLight = Desi.Chargeable(new Size(500, 400, 300), grossWeightGrams: 800, Standard);

        Assert.Equal(5m, smallButHeavy); // 0.33 desi vs 4.2 kg → 5
        Assert.Equal(20m, largeButLight); // 20 desi vs 0.8 kg → 20
    }

    [Fact]
    public void Divisor_must_be_positive()
    {
        var broken = Standard with { VolumetricDivisor = 0 };

        Assert.Throws<ArgumentOutOfRangeException>(() => Desi.Volumetric(new Size(100, 100, 100), broken));
    }
}
