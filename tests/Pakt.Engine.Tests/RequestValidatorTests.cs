namespace Pakt.Engine.Tests;

public class RequestValidatorTests
{
    private static readonly CarrierRule Standard = new("standard", "Standard");
    private static readonly Item Cup = new("cup", "Cup", new Size(80, 80, 100), 200);
    private static readonly BoxType Box = new("b", "Box", new Size(200, 200, 200), new Size(210, 210, 210));

    public static TheoryData<PackRequest, string> Invalid => new()
    {
        { new PackRequest([Cup, Cup], [Box], Standard), "Item id 'cup' is used more than once." },
        { new PackRequest([Cup with { Size = new Size(0, 10, 10) }], [Box], Standard), "Item 'cup' must be larger than zero in every dimension." },
        { new PackRequest([Cup with { WeightGrams = -1 }], [Box], Standard), "Item 'cup' has a negative weight." },
        { new PackRequest([Cup with { Quantity = -1 }], [Box], Standard), "Item 'cup' has a negative quantity." },
        { new PackRequest([Cup with { Quantity = 501 }], [Box], Standard), "An order may hold at most 500 units; this one has 501." },
        { new PackRequest([Cup], [Box, Box], Standard), "Box id 'b' is used more than once." },
        { new PackRequest([Cup], [Box with { Outer = new Size(190, 210, 210) }], Standard), "Box 'b' is smaller outside than inside." },
        { new PackRequest([Cup], [Box with { TareWeightGrams = 300, MaxWeightGrams = 300 }], Standard), "Box 'b' weight limit must be more than its tare weight." },
        { new PackRequest([Cup], [Box], Standard with { VolumetricDivisor = 0 }), "Volumetric divisor must be positive." },
        { new PackRequest([Cup], [Box], Standard, new PackOptions(MaxBoxes: 0)), "Max boxes must be between 1 and 20." },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void Rejects_malformed_requests(PackRequest request, string message)
    {
        var error = Assert.Throws<ArgumentException>(() => new Packer().Pack(request));

        Assert.StartsWith(message, error.Message, StringComparison.Ordinal);
    }
}
