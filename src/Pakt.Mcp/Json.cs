using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

using ModelContextProtocol;

namespace Pakt.Mcp;

/// <summary>Serializer settings for tool inputs and outputs: camelCase names, snake_case enum values, nulls left out.</summary>
internal static class Json
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,

            // Keep ×, →, and Turkish letters readable in the text content the model sees.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        // Insert first: the SDK's defaults already carry a PascalCase enum converter, and the first match wins.
        options.Converters.Insert(0, new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        options.MakeReadOnly();
        return options;
    }
}
