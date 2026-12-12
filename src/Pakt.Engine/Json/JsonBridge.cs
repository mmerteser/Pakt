using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Pakt.Engine.Json;

/// <summary>
/// String in, string out: the whole engine behind two calls, for hosts that cross a language boundary.
/// Never throws for bad input; the error comes back in the envelope as <c>{"error": "..."}</c>.
/// </summary>
public static class JsonBridge
{
    private static readonly Packer Packer = new();

    /// <summary>Takes a <see cref="PackRequest"/> as JSON, returns <c>{"result": PackResult}</c> or <c>{"error": message}</c>.</summary>
    public static string Pack(string requestJson) =>
        Run(requestJson, Info<PackRequest>(), Info<Envelope<PackResult>>(), Packer.Pack);

    /// <summary>Takes a <see cref="DesiRequest"/> as JSON, returns <c>{"result": DesiResult}</c> or <c>{"error": message}</c>.</summary>
    public static string CalculateDesi(string requestJson) =>
        Run(requestJson, Info<DesiRequest>(), Info<Envelope<DesiResult>>(), static r =>
        {
            if (r.Outer.LengthMm <= 0 || r.Outer.WidthMm <= 0 || r.Outer.HeightMm <= 0)
            {
                throw new ArgumentException("Outer size must be larger than zero in every dimension.");
            }

            if (r.GrossWeightGrams < 0)
            {
                throw new ArgumentException("Gross weight must not be negative.");
            }

            return new DesiResult(
                Desi.Volumetric(r.Outer, r.Carrier),
                Desi.Actual(r.GrossWeightGrams, r.Carrier),
                Desi.Chargeable(r.Outer, r.GrossWeightGrams, r.Carrier));
        });

    private static string Run<TIn, TOut>(string json, JsonTypeInfo<TIn> input, JsonTypeInfo<Envelope<TOut>> output, Func<TIn, TOut> work)
        where TOut : class
    {
        Envelope<TOut> envelope;
        try
        {
            var request = JsonSerializer.Deserialize(json, input) ?? throw new ArgumentException("Request is empty.");
            envelope = new Envelope<TOut>(work(request), null);
        }
        catch (JsonException e)
        {
            envelope = new Envelope<TOut>(null, $"Request is not valid JSON for the engine: {e.Message}");
        }
        catch (ArgumentException e)
        {
            // Validation messages carry a parameter name suffix that means nothing outside .NET.
            envelope = new Envelope<TOut>(null, e.ParamName is null ? e.Message : e.Message.Replace($" (Parameter '{e.ParamName}')", "", StringComparison.Ordinal));
        }

        return JsonSerializer.Serialize(envelope, output);
    }

    private static JsonTypeInfo<T> Info<T>() => (JsonTypeInfo<T>)EngineJson.Options.GetTypeInfo(typeof(T));
}
