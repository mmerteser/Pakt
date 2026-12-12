using System.Text.Json;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Pakt.Mcp;

/// <summary>
/// Arguments that do not match a tool's schema (a decimal where whole millimetres are expected, a missing required
/// field, an unknown rounding name) fail while the SDK binds them, before the tool runs, and the SDK then answers with
/// a bare "An error occurred". This filter turns those failures into a tool error that names the JSON path and
/// the unit rules, so the model can fix the call.
/// </summary>
internal static class ArgumentErrorFilter
{
    public const string UnitRules =
        "Sizes are whole millimetres and weights whole grams, without decimals (cm × 10 → mm, kg × 1000 → g); " +
        "rounding is up_to_whole, up_to_half or none.";

    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Create(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (context, cancellationToken) =>
        {
            try
            {
                return await next(context, cancellationToken);
            }
            catch (JsonException ex)
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content = [new TextContentBlock { Text = Explain(context.Params?.Name, ex) }],
                };
            }
        };

    internal static string Explain(string? tool, JsonException ex)
    {
        // "… Path: $[0].weightG | LineNumber: 0 | BytePositionInLine: 56." → keep the reason and the path only.
        var message = ex.Message;
        var cut = message.IndexOf(" | LineNumber", StringComparison.Ordinal);
        if (cut >= 0)
        {
            message = message[..cut] + ".";
        }

        message = message
            .Replace("System.Int32", "a whole number", StringComparison.Ordinal)
            .Replace("System.Collections.Generic.IReadOnlyList`1", "a list of ", StringComparison.Ordinal)
            .Replace("Pakt.Mcp.", string.Empty, StringComparison.Ordinal);
        return $"The arguments of {tool ?? "the tool"} could not be read: {message} {UnitRules}";
    }
}
