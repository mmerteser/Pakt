using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Pakt.Engine.Json;

/// <summary>
/// The engine's JSON shape for hosts that speak JSON (the WebAssembly bridge): camelCase names, enums as strings.
/// Built with the System.Text.Json source generator, so it needs no reflection and survives trimming.
/// </summary>
public static class EngineJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(EngineJsonContext.Default.Options)
        {
            // Volume is derived from the three edges; writing it out would only invite inconsistent input.
            TypeInfoResolver = EngineJsonContext.Default.WithAddedModifier(static info =>
            {
                if (info.Type == typeof(Size))
                {
                    for (var i = info.Properties.Count - 1; i >= 0; i--)
                    {
                        if (info.Properties[i].Name == "volumeMm3")
                        {
                            info.Properties.RemoveAt(i);
                        }
                    }
                }
            }),
        };
        options.MakeReadOnly();
        return options;
    }
}

/// <summary>Input of <see cref="JsonBridge.CalculateDesi"/>.</summary>
public sealed record DesiRequest(Size Outer, int GrossWeightGrams, CarrierRule Carrier);

/// <summary>Output of <see cref="JsonBridge.CalculateDesi"/>.</summary>
public sealed record DesiResult(decimal Desi, decimal Kilograms, decimal ChargeableWeight);

/// <summary>Either a result or an error message; exactly one is set.</summary>
public sealed record Envelope<T>(T? Result, string? Error)
    where T : class;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(PackRequest))]
[JsonSerializable(typeof(Envelope<PackResult>))]
[JsonSerializable(typeof(DesiRequest))]
[JsonSerializable(typeof(Envelope<DesiResult>))]
internal sealed partial class EngineJsonContext : JsonSerializerContext;
