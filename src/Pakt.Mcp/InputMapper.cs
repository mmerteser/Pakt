using ModelContextProtocol;

using Pakt.Engine;

namespace Pakt.Mcp;

/// <summary>
/// Turns tool inputs into engine types. Every problem is collected and reported at once, each with the field path,
/// the wrong value and how to fix it, so the model can correct the whole call in one retry.
/// </summary>
internal static class InputMapper
{
    /// <summary>Largest accepted length: 10 m. Anything bigger is almost surely a unit mistake.</summary>
    public const int MaxLengthMm = 10_000;

    /// <summary>Largest accepted weight: 1 t.</summary>
    public const int MaxWeightG = 1_000_000;

    /// <summary>Upper bound on units in one order, to keep a single call fast.</summary>
    public const int MaxUnits = 500;

    public static CarrierRule Carrier(int divisor, RoundingInput rounding)
    {
        var errors = new Errors();
        if (divisor is <= 0 or > 100_000)
        {
            errors.Add($"divisor is {divisor} but must be a positive whole number such as 3000 (the common default) or 5000.");
        }

        errors.ThrowIfAny();
        var engineRounding = rounding switch
        {
            RoundingInput.UpToHalf => DesiRounding.UpToHalf,
            RoundingInput.None => DesiRounding.None,
            _ => DesiRounding.UpToWhole,
        };
        return new CarrierRule("custom", $"Divisor {divisor}", divisor, engineRounding);
    }

    /// <summary>Checks a single parcel's outer size and gross weight.</summary>
    public static Size Parcel(int lengthMm, int widthMm, int heightMm, int weightG)
    {
        var errors = new Errors();
        Length(errors, "lengthMm", lengthMm);
        Length(errors, "widthMm", widthMm);
        Length(errors, "heightMm", heightMm);
        Weight(errors, "weightG", weightG, allowZero: true);
        errors.ThrowIfAny();
        return new Size(lengthMm, widthMm, heightMm);
    }

    public static IReadOnlyList<Item> Items(IReadOnlyList<ItemInput>? items)
    {
        var errors = new Errors();
        if (items is null || items.Count == 0)
        {
            errors.Add("items is empty. Give at least one product line with lengthMm, widthMm, heightMm (mm) and weightG (g).");
            errors.ThrowIfAny();
        }

        var result = new List<Item>(items!.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < items.Count; i++)
        {
            var input = items[i];
            var path = $"items[{i}]";
            var id = DefaultId(input.Id, input.Name, $"item-{i + 1}", items, i, static x => (x.Id, x.Name));
            if (!ids.Add(id))
            {
                errors.Add($"{path}.id \"{id}\" is used twice. Give each product line its own id, or use quantity for identical units.");
            }

            Length(errors, $"{path}.lengthMm", input.LengthMm);
            Length(errors, $"{path}.widthMm", input.WidthMm);
            Length(errors, $"{path}.heightMm", input.HeightMm);
            Weight(errors, $"{path}.weightG", input.WeightG, allowZero: false);
            if (input.Quantity is < 1 or > MaxUnits)
            {
                errors.Add($"{path}.quantity is {input.Quantity} but must be between 1 and {MaxUnits}.");
            }

            result.Add(new Item(
                id,
                string.IsNullOrWhiteSpace(input.Name) ? id : input.Name.Trim(),
                new Size(input.LengthMm, input.WidthMm, input.HeightMm),
                input.WeightG,
                input.Quantity,
                input.KeepUpright ? Orientation.KeepUpright : Orientation.Any));
        }

        var units = result.Sum(static i => (long)i.Quantity);
        if (units > MaxUnits)
        {
            errors.Add($"The order has {units} units in total; at most {MaxUnits} are accepted in one call.");
        }

        errors.ThrowIfAny();
        return result;
    }

    public static IReadOnlyList<BoxType> Boxes(IReadOnlyList<BoxInput> boxes, string field = "boxes")
    {
        var errors = new Errors();
        var result = new List<BoxType>(boxes.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < boxes.Count; i++)
        {
            var input = boxes[i];
            var path = $"{field}[{i}]";
            var id = DefaultId(input.Id, input.Name, $"box-{i + 1}", boxes, i, static x => (x.Id, x.Name));
            if (!ids.Add(id))
            {
                errors.Add($"{path}.id \"{id}\" is used twice. Give each box its own id.");
            }

            Length(errors, $"{path}.innerLengthMm", input.InnerLengthMm);
            Length(errors, $"{path}.innerWidthMm", input.InnerWidthMm);
            Length(errors, $"{path}.innerHeightMm", input.InnerHeightMm);
            var inner = new Size(input.InnerLengthMm, input.InnerWidthMm, input.InnerHeightMm);

            var outer = inner;
            int?[] outerParts = [input.OuterLengthMm, input.OuterWidthMm, input.OuterHeightMm];
            var given = outerParts.Count(static p => p.HasValue);
            if (given == 3)
            {
                outer = new Size(input.OuterLengthMm!.Value, input.OuterWidthMm!.Value, input.OuterHeightMm!.Value);
                Length(errors, $"{path}.outerLengthMm", outer.LengthMm);
                Length(errors, $"{path}.outerWidthMm", outer.WidthMm);
                Length(errors, $"{path}.outerHeightMm", outer.HeightMm);
                if (outer.LengthMm < inner.LengthMm || outer.WidthMm < inner.WidthMm || outer.HeightMm < inner.HeightMm)
                {
                    errors.Add($"{path}: the outer size {Format(outer)} is smaller than the inner size {Format(inner)} " +
                        "on some side. Outer sizes include the walls and must be at least the inner sizes, in the same order (length, width, height).");
                }
            }
            else if (given > 0)
            {
                errors.Add($"{path}: give all three outer sizes (outerLengthMm, outerWidthMm, outerHeightMm) or none of them.");
            }

            Weight(errors, $"{path}.tareWeightG", input.TareWeightG, allowZero: true);
            if (input.MaxWeightG is { } max)
            {
                Weight(errors, $"{path}.maxWeightG", max, allowZero: false);
            }

            result.Add(new BoxType(
                id,
                string.IsNullOrWhiteSpace(input.Name) ? id : input.Name.Trim(),
                inner,
                outer,
                input.TareWeightG,
                input.MaxWeightG));
        }

        errors.ThrowIfAny();
        return result;
    }

    /// <summary>
    /// The given id; else the name, if no other entry uses it as name or id; else the positional fallback.
    /// Results then read "Kupa" instead of "item-1" when the model only passed names.
    /// </summary>
    private static string DefaultId<T>(string? id, string? name, string fallback, IReadOnlyList<T> all, int index, Func<T, (string? Id, string? Name)> key)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            return id.Trim();
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return fallback;
        }

        var trimmed = name.Trim();
        var clash = all.Where((_, j) => j != index).Select(key)
            .Any(other => string.Equals(other.Id?.Trim(), trimmed, StringComparison.Ordinal)
                || string.Equals(other.Name?.Trim(), trimmed, StringComparison.Ordinal));
        return clash ? fallback : trimmed;
    }

    public static string Format(Size size) => $"{size.LengthMm}×{size.WidthMm}×{size.HeightMm} mm";

    private static void Length(Errors errors, string path, int value)
    {
        if (value <= 0)
        {
            errors.Add($"{path} is {value} but must be a positive whole number of millimetres (cm × 10).");
        }
        else if (value > MaxLengthMm)
        {
            errors.Add($"{path} is {value} mm ({value / 1000m} m), more than the {MaxLengthMm} mm limit. Was the value already in mm? Do not multiply twice.");
        }
    }

    private static void Weight(Errors errors, string path, int value, bool allowZero)
    {
        if (value < 0 || (value == 0 && !allowZero))
        {
            errors.Add($"{path} is {value} but must be a {(allowZero ? "non-negative" : "positive")} whole number of grams (kg × 1000).");
        }
        else if (value > MaxWeightG)
        {
            errors.Add($"{path} is {value} g, more than the {MaxWeightG} g limit. Was the value already in grams? Do not multiply twice.");
        }
    }

    private sealed class Errors
    {
        private readonly List<string> _messages = [];

        public void Add(string message) => _messages.Add(message);

        public void ThrowIfAny()
        {
            if (_messages.Count == 1)
            {
                throw new McpException(_messages[0]);
            }

            if (_messages.Count > 1)
            {
                throw new McpException($"{_messages.Count} problems: " + string.Join(" | ", _messages));
            }
        }
    }
}
