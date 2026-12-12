using System.Text.Json;

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Pakt.Mcp.Tests;

/// <summary>Starts the real server as a child process (`dotnet Pakt.Mcp.dll`) and talks to it over stdio with the SDK's client.</summary>
public sealed class ServerProcess : IAsyncLifetime
{
    public McpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "pakt",
            Command = "dotnet",
            Arguments = [Path.Combine(AppContext.BaseDirectory, "Pakt.Mcp.dll")],
        });
        Client = await McpClient.CreateAsync(transport);
    }

    public async Task DisposeAsync() => await Client.DisposeAsync();
}

public class StdioServerTests(ServerProcess server) : IClassFixture<ServerProcess>
{
    private McpClient Client => server.Client;

    [Fact]
    public void Server_introduces_itself_with_usage_instructions()
    {
        Assert.Equal("pakt", Client.ServerInfo?.Name);
        Assert.Contains("millimetres (mm)", Client.ServerInstructions, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lists_the_four_tools_as_read_only_with_output_schemas()
    {
        var tools = await Client.ListToolsAsync();

        Assert.Equal(
            ["calculate_desi", "compare_boxes", "pack_order", "recommend_box_set"],
            tools.Select(t => t.Name).Order(StringComparer.Ordinal));
        Assert.All(tools, t =>
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Description));
            Assert.True(t.ProtocolTool.Annotations?.ReadOnlyHint);
            Assert.NotNull(t.ProtocolTool.OutputSchema);
        });
    }

    [Fact]
    public async Task Every_input_field_is_described_and_sizes_and_weights_carry_their_unit()
    {
        foreach (var tool in await Client.ListToolsAsync())
        {
            foreach (var (path, property) in Properties(tool.JsonSchema, tool.Name))
            {
                Assert.True(property.TryGetProperty("description", out var d) && d.GetString()!.Length > 0, $"{path} has no description");
                var name = path[(path.LastIndexOf('.') + 1)..];
                if (name.EndsWith("Mm", StringComparison.Ordinal))
                {
                    Assert.Contains("mm", d.GetString(), StringComparison.Ordinal);
                }

                if (name.EndsWith('G'))
                {
                    Assert.Contains("grams", d.GetString(), StringComparison.Ordinal);
                }
            }
        }
    }

    [Fact]
    public async Task Calculate_desi_returns_structured_content()
    {
        var result = await Client.CallToolAsync(
            "calculate_desi",
            new Dictionary<string, object?> { ["lengthMm"] = 400, ["widthMm"] = 300, ["heightMm"] = 250, ["weightG"] = 2500, ["rounding"] = "up_to_whole" });

        Assert.NotEqual(true, result.IsError);
        var content = JsonSerializer.SerializeToElement(result.StructuredContent);
        Assert.Equal(10m, content.GetProperty("desi").GetDecimal());
        Assert.Equal(3m, content.GetProperty("actualKg").GetDecimal());
        Assert.Equal("desi", content.GetProperty("chargedBy").GetString());
        Assert.Contains("chargeable = max(10, 3) = 10", Text(result), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Bad_input_comes_back_as_a_tool_error_the_model_can_act_on()
    {
        var result = await Client.CallToolAsync(
            "pack_order",
            new Dictionary<string, object?>
            {
                ["items"] = new[] { new { lengthMm = 12, widthMm = 8, heightMm = -5, weightG = 300 } },
            });

        Assert.True(result.IsError);
        Assert.Contains("items[0].heightMm is -5 but must be a positive whole number of millimetres (cm × 10).", Text(result), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Arguments_of_the_wrong_type_name_the_path_and_the_unit_rules()
    {
        // A model that forgot to convert kilograms sends 0.35 where whole grams are expected.
        var result = await Client.CallToolAsync(
            "pack_order",
            new Dictionary<string, object?>
            {
                ["items"] = new[] { new { lengthMm = 120, widthMm = 90, heightMm = 100, weightG = 0.35 } },
            });

        Assert.True(result.IsError);
        Assert.Equal(
            "The arguments of pack_order could not be read: The JSON value could not be converted to a whole number. Path: $[0].weightG. " +
            ArgumentErrorFilter.UnitRules,
            Text(result));
    }

    [Fact]
    public async Task Pack_order_runs_the_engine_and_returns_the_cheapest_box()
    {
        // 190 × 190 × 90 fits the 200 × 200 × 100 box (desi 2) and the 200³ cube (desi 3).
        var result = await Client.CallToolAsync(
            "pack_order",
            new Dictionary<string, object?>
            {
                ["items"] = new[] { new { lengthMm = 190, widthMm = 190, heightMm = 90, weightG = 100 } },
                ["boxes"] = new object[]
                {
                    new { id = "cube", innerLengthMm = 200, innerWidthMm = 200, innerHeightMm = 200, outerLengthMm = 200, outerWidthMm = 200, outerHeightMm = 200 },
                    new { id = "flat", innerLengthMm = 200, innerWidthMm = 200, innerHeightMm = 100, outerLengthMm = 200, outerWidthMm = 200, outerHeightMm = 100 },
                },
            });

        Assert.NotEqual(true, result.IsError);
        var content = JsonSerializer.SerializeToElement(result.StructuredContent);
        Assert.Equal(2m, content.GetProperty("totalChargeableWeight").GetDecimal());
        Assert.Equal("flat", content.GetProperty("boxes")[0].GetProperty("boxId").GetString());
    }

    [Fact]
    public async Task Recommend_box_set_reads_the_sample_history_file()
    {
        var result = await Client.CallToolAsync(
            "recommend_box_set",
            new Dictionary<string, object?>
            {
                ["boxCount"] = 3,
                ["historyFile"] = Path.Combine(AppContext.BaseDirectory, "Data", "ornek-siparisler.csv"),
            });

        Assert.NotEqual(true, result.IsError);
        var content = JsonSerializer.SerializeToElement(result.StructuredContent);
        Assert.Equal(120, content.GetProperty("orders").GetInt32());
        Assert.Equal("generated", content.GetProperty("candidateSource").GetString());
        Assert.Equal(3, content.GetProperty("recommended").GetProperty("boxes").GetArrayLength());
        Assert.Equal(120, content.GetProperty("ordersByBox").EnumerateObject().Sum(p => p.Value.GetArrayLength())
            + content.GetProperty("recommended").GetProperty("unfitOrderIds").GetArrayLength());
    }

    [Fact]
    public async Task Sample_boxes_resource_is_labelled_and_matches_the_box_input_shape()
    {
        var resource = Assert.Single(await Client.ListResourcesAsync());
        Assert.Equal("pakt://boxes/samples", resource.Uri);

        var read = await Client.ReadResourceAsync(resource.Uri);
        var json = JsonDocument.Parse(Assert.IsType<TextResourceContents>(Assert.Single(read.Contents)).Text).RootElement;

        Assert.Contains("örnek", json.GetProperty("note").GetString(), StringComparison.Ordinal);
        var boxes = json.GetProperty("boxes").EnumerateArray().ToArray();
        Assert.Equal(6, boxes.Length);
        Assert.All(boxes, b => Assert.StartsWith("Örnek ", b.GetProperty("name").GetString(), StringComparison.Ordinal));
        Assert.Equal(200, boxes[0].GetProperty("innerLengthMm").GetInt32());
    }

    [Fact]
    public async Task Analysis_prompt_fills_in_its_arguments()
    {
        var prompt = Assert.Single(await Client.ListPromptsAsync());
        Assert.Equal("shipping_cost_analysis", prompt.Name);

        var result = await Client.GetPromptAsync(prompt.Name, new Dictionary<string, object?> { ["history"] = "/data/orders.csv", ["boxCount"] = 3 });

        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Messages).Content).Text;
        Assert.Contains("Sipariş geçmişim: /data/orders.csv", text, StringComparison.Ordinal);
        Assert.Contains("stokta tutmam gereken 3 farklı kutu ölçüsünü", text, StringComparison.Ordinal);
    }

    private static string Text(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(static c => c.Text));

    /// <summary>Every property in a JSON schema, nested objects and array items included, with a dotted path.</summary>
    private static IEnumerable<(string Path, JsonElement Property)> Properties(JsonElement schema, string path)
    {
        if (schema.TryGetProperty("items", out var items))
        {
            foreach (var p in Properties(items, path + "[]"))
            {
                yield return p;
            }
        }

        if (!schema.TryGetProperty("properties", out var properties))
        {
            yield break;
        }

        foreach (var property in properties.EnumerateObject())
        {
            var childPath = $"{path}.{property.Name}";
            yield return (childPath, property.Value);
            foreach (var p in Properties(property.Value, childPath))
            {
                yield return p;
            }
        }
    }
}
