using System.Text.Json;
using Pakt.Engine.Json;

namespace Pakt.Engine.Tests;

public class JsonBridgeTests
{
    private const string Request = """
        {
          "items": [
            { "id": "mug", "name": "Mug", "size": { "lengthMm": 200, "widthMm": 150, "heightMm": 100 }, "weightGrams": 500 },
            { "id": "vase", "name": "Vase", "size": { "lengthMm": 100, "widthMm": 100, "heightMm": 140 }, "weightGrams": 300,
              "quantity": 2, "orientation": "keepUpright" }
          ],
          "boxes": [
            { "id": "small", "name": "Small", "inner": { "lengthMm": 250, "widthMm": 200, "heightMm": 150 },
              "outer": { "lengthMm": 260, "widthMm": 210, "heightMm": 160 }, "tareWeightGrams": 100 },
            { "id": "large", "name": "Large", "inner": { "lengthMm": 400, "widthMm": 300, "heightMm": 300 },
              "outer": { "lengthMm": 410, "widthMm": 310, "heightMm": 310 } }
          ],
          "carrier": { "id": "standard", "name": "Standard" }
        }
        """;

    [Fact]
    public void Packs_a_camel_case_request_and_applies_defaults()
    {
        using var doc = JsonDocument.Parse(JsonBridge.Pack(Request));
        var root = doc.RootElement;

        Assert.False(root.TryGetProperty("error", out _));
        var result = root.GetProperty("result");
        Assert.Equal(4, result.GetProperty("boxes").EnumerateArray().SelectMany(b => b.GetProperty("placements").EnumerateArray()).Count() + result.GetProperty("unplaced").GetArrayLength() + 1);
        Assert.Equal(2, result.GetProperty("alternatives").GetArrayLength());

        var placement = result.GetProperty("boxes")[0].GetProperty("placements")[0];
        Assert.True(placement.TryGetProperty("itemId", out _));
        Assert.False(placement.GetProperty("size").TryGetProperty("volumeMm3", out _));
    }

    [Fact]
    public void Matches_the_engine_called_directly()
    {
        var request = JsonSerializer.Deserialize<PackRequest>(Request, EngineJson.Options)!;
        var direct = new Packer().Pack(request);

        using var doc = JsonDocument.Parse(JsonBridge.Pack(Request));
        var viaJson = doc.RootElement.GetProperty("result");

        Assert.Equal(direct.TotalChargeableWeight, viaJson.GetProperty("totalChargeableWeight").GetDecimal());
        Assert.Equal(direct.Boxes.Select(b => b.BoxTypeId), viaJson.GetProperty("boxes").EnumerateArray().Select(b => b.GetProperty("boxTypeId").GetString()));
        Assert.Equal(Orientation.KeepUpright, request.Items[1].Orientation);
        Assert.Equal(1, request.Items[0].Quantity);
    }

    [Theory]
    [InlineData("not json", "Request is not valid JSON for the engine")]
    [InlineData("""{ "items": [], "boxes": [] }""", "Request is not valid JSON for the engine")]
    [InlineData("null", "Request is empty.")]
    public void Malformed_json_comes_back_as_an_error(string json, string expected)
    {
        using var doc = JsonDocument.Parse(JsonBridge.Pack(json));

        Assert.StartsWith(expected, doc.RootElement.GetProperty("error").GetString(), StringComparison.Ordinal);
        Assert.False(doc.RootElement.TryGetProperty("result", out _));
    }

    [Fact]
    public void Validation_errors_come_back_without_dotnet_details()
    {
        var json = Request.Replace("\"id\": \"vase\"", "\"id\": \"mug\"", StringComparison.Ordinal);

        using var doc = JsonDocument.Parse(JsonBridge.Pack(json));

        Assert.Equal("Item id 'mug' is used more than once.", doc.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public void Calculates_desi_kilograms_and_chargeable_weight()
    {
        const string json = """
            { "outer": { "lengthMm": 300, "widthMm": 200, "heightMm": 150 }, "grossWeightGrams": 3400,
              "carrier": { "id": "c", "name": "C", "volumetricDivisor": 3000, "rounding": "upToHalf" } }
            """;

        using var doc = JsonDocument.Parse(JsonBridge.CalculateDesi(json));
        var result = doc.RootElement.GetProperty("result");

        Assert.Equal(3m, result.GetProperty("desi").GetDecimal());
        Assert.Equal(3.5m, result.GetProperty("kilograms").GetDecimal());
        Assert.Equal(3.5m, result.GetProperty("chargeableWeight").GetDecimal());
    }
}
