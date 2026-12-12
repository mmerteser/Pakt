namespace Pakt.Engine;

/// <summary>Rejects requests the engine cannot reason about, with a message a host can show as is.</summary>
public static class RequestValidator
{
    /// <exception cref="ArgumentException">The request is malformed.</exception>
    public static void Validate(PackRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Items is null) throw Invalid("Items are missing.");
        if (request.Boxes is null) throw Invalid("Boxes are missing.");
        if (request.Carrier is null) throw Invalid("Carrier rule is missing.");
        if (request.Carrier.VolumetricDivisor <= 0) throw Invalid("Volumetric divisor must be positive.");
        if (!Enum.IsDefined(request.Carrier.Rounding)) throw Invalid("Unknown desi rounding.");

        var itemIds = new HashSet<string>(StringComparer.Ordinal);
        long units = 0;
        foreach (var item in request.Items)
        {
            if (item is null) throw Invalid("An item is missing.");
            if (string.IsNullOrWhiteSpace(item.Id)) throw Invalid("Every item needs an id.");
            if (!itemIds.Add(item.Id)) throw Invalid($"Item id '{item.Id}' is used more than once.");
            RequirePositive(item.Size, $"Item '{item.Id}'");
            if (item.WeightGrams < 0) throw Invalid($"Item '{item.Id}' has a negative weight.");
            if (item.Quantity < 0) throw Invalid($"Item '{item.Id}' has a negative quantity.");
            if (!Enum.IsDefined(item.Orientation)) throw Invalid($"Item '{item.Id}' has an unknown orientation.");
            units += item.Quantity;
        }

        if (units > Packer.MaxUnits)
        {
            throw Invalid($"An order may hold at most {Packer.MaxUnits} units; this one has {units}.");
        }

        var boxIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var box in request.Boxes)
        {
            if (box is null) throw Invalid("A box is missing.");
            if (string.IsNullOrWhiteSpace(box.Id)) throw Invalid("Every box needs an id.");
            if (!boxIds.Add(box.Id)) throw Invalid($"Box id '{box.Id}' is used more than once.");
            RequirePositive(box.Inner, $"Box '{box.Id}' inner size");
            RequirePositive(box.Outer, $"Box '{box.Id}' outer size");
            if (box.Outer.LengthMm < box.Inner.LengthMm || box.Outer.WidthMm < box.Inner.WidthMm || box.Outer.HeightMm < box.Inner.HeightMm)
            {
                throw Invalid($"Box '{box.Id}' is smaller outside than inside.");
            }

            if (box.TareWeightGrams < 0) throw Invalid($"Box '{box.Id}' has a negative tare weight.");
            if (box.MaxWeightGrams is { } max && max <= box.TareWeightGrams)
            {
                throw Invalid($"Box '{box.Id}' weight limit must be more than its tare weight.");
            }
        }

        if (request.Options is { } options && (options.MaxBoxes < 1 || options.MaxBoxes > Packer.MaxBoxesLimit))
        {
            throw Invalid($"Max boxes must be between 1 and {Packer.MaxBoxesLimit}.");
        }
    }

    private static void RequirePositive(Size size, string what)
    {
        if (size.LengthMm <= 0 || size.WidthMm <= 0 || size.HeightMm <= 0)
        {
            throw Invalid($"{what} must be larger than zero in every dimension.");
        }
    }

    private static ArgumentException Invalid(string message) => new(message, "request");
}
