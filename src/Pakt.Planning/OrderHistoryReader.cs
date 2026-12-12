using System.Globalization;
using System.Text;
using System.Text.Json;

using Pakt.Engine;

namespace Pakt.Planning;

/// <summary>Thrown when an order history cannot be read. The message says where and how to fix it.</summary>
public sealed class OrderHistoryFormatException(string message) : FormatException(message);

/// <summary>
/// Reads an order history from CSV or JSON.
/// </summary>
/// <remarks>
/// <para>
/// One row per product line, with these columns (header names are case-insensitive):
/// <c>order_id, product, length_mm, width_mm, height_mm, weight_g</c>, and optionally <c>quantity</c> (default 1)
/// and <c>keep_upright</c> (true/false, default false). <c>weight_g</c> is the weight of one unit.
/// Rows that share an <c>order_id</c> form one order; orders keep the order of their first row.
/// </para>
/// <para>
/// CSV may be separated by comma, semicolon or tab (taken from the header line) and may quote fields with double quotes.
/// JSON is either an array of row objects with the same keys, or an array of
/// <c>{ "order_id": ..., "items": [ { "product": ..., ... } ] }</c> objects.
/// </para>
/// </remarks>
public static class OrderHistoryReader
{
    public static readonly IReadOnlyList<string> RequiredColumns =
        ["order_id", "product", "length_mm", "width_mm", "height_mm", "weight_g"];

    private const string ColumnHelp =
        "Expected columns: order_id, product, length_mm, width_mm, height_mm, weight_g, and optionally quantity and keep_upright.";

    /// <summary>Reads JSON if the text starts with '[' or '{', CSV otherwise.</summary>
    public static IReadOnlyList<HistoricalOrder> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var trimmed = text.TrimStart('﻿', ' ', '\t', '\r', '\n');
        return trimmed.StartsWith('[') || trimmed.StartsWith('{') ? ParseJson(trimmed) : ParseCsv(trimmed);
    }

    public static IReadOnlyList<HistoricalOrder> ParseCsv(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var lines = text.TrimStart('﻿').Split('\n');
        var headerIndex = Array.FindIndex(lines, static l => !string.IsNullOrWhiteSpace(l));
        if (headerIndex < 0)
        {
            throw new OrderHistoryFormatException($"The order history is empty. {ColumnHelp}");
        }

        var headerLine = lines[headerIndex].TrimEnd('\r');
        var delimiter = DetectDelimiter(headerLine);
        var header = SplitCsvLine(headerLine, delimiter, headerIndex + 1)
            .Select(static h => h.Trim().ToLowerInvariant())
            .ToArray();
        var columns = MapColumns(header);

        var builder = new OrdersBuilder();
        for (var i = headerIndex + 1; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var lineNumber = i + 1;
            var fields = SplitCsvLine(line, delimiter, lineNumber);
            string? Field(string name) =>
                columns.TryGetValue(name, out var index) && index < fields.Count ? fields[index].Trim() : null;

            builder.Add(ReadRow(Field, $"line {lineNumber}"));
        }

        return builder.Build();
    }

    public static IReadOnlyList<HistoricalOrder> ParseJson(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        }
        catch (JsonException ex)
        {
            throw new OrderHistoryFormatException($"The order history is not valid JSON: {ex.Message}");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Array)
            {
                throw new OrderHistoryFormatException(
                    "The JSON order history must be an array of rows (or of orders with an \"items\" array). " + ColumnHelp);
            }

            var builder = new OrdersBuilder();
            var index = 0;
            foreach (var element in root.EnumerateArray())
            {
                var where = $"element [{index}]";
                if (element.ValueKind != JsonValueKind.Object)
                {
                    throw new OrderHistoryFormatException($"{where} must be an object. {ColumnHelp}");
                }

                if (TryGetProperty(element, "items", out var items))
                {
                    if (items.ValueKind != JsonValueKind.Array)
                    {
                        throw new OrderHistoryFormatException($"{where}.items must be an array of product lines.");
                    }

                    var orderId = JsonField(element, "order_id");
                    var itemIndex = 0;
                    foreach (var item in items.EnumerateArray())
                    {
                        var itemWhere = $"{where}.items[{itemIndex++}]";
                        builder.Add(ReadRow(name => name == "order_id" ? orderId : JsonField(item, name), itemWhere));
                    }
                }
                else
                {
                    builder.Add(ReadRow(name => JsonField(element, name), where));
                }

                index++;
            }

            return builder.Build();
        }
    }

    private static Row ReadRow(Func<string, string?> field, string where)
    {
        var orderId = field("order_id");
        if (string.IsNullOrWhiteSpace(orderId))
        {
            throw new OrderHistoryFormatException($"{where}: order_id is empty.");
        }

        var product = field("product");
        if (string.IsNullOrWhiteSpace(product))
        {
            throw new OrderHistoryFormatException($"{where}: product is empty.");
        }

        var size = new Size(
            PositiveInt(field, "length_mm", where, "millimetres; multiply centimetres by 10"),
            PositiveInt(field, "width_mm", where, "millimetres; multiply centimetres by 10"),
            PositiveInt(field, "height_mm", where, "millimetres; multiply centimetres by 10"));
        var weight = PositiveInt(field, "weight_g", where, "grams per unit; multiply kilograms by 1000");
        var quantity = string.IsNullOrWhiteSpace(field("quantity"))
            ? 1
            : PositiveInt(field, "quantity", where, "number of units");
        var upright = ParseBool(field("keep_upright"), where);

        return new Row(orderId.Trim(), product.Trim(), size, weight, quantity, upright);
    }

    private static int PositiveInt(Func<string, string?> field, string name, string where, string unitHint)
    {
        var raw = field(name);
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new OrderHistoryFormatException($"{where}: {name} is missing ({unitHint}).");
        }

        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            throw new OrderHistoryFormatException(
                $"{where}: {name} is \"{raw}\" but must be a whole number ({unitHint}).");
        }

        if (value <= 0)
        {
            throw new OrderHistoryFormatException($"{where}: {name} is {value} but must be greater than 0 ({unitHint}).");
        }

        return value;
    }

    private static bool ParseBool(string? raw, string where) => raw?.Trim().ToLowerInvariant() switch
    {
        null or "" or "false" or "0" or "no" => false,
        "true" or "1" or "yes" => true,
        _ => throw new OrderHistoryFormatException($"{where}: keep_upright is \"{raw}\" but must be true or false."),
    };

    private static Dictionary<string, int> MapColumns(string[] header)
    {
        var columns = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < header.Length; i++)
        {
            if (!columns.TryAdd(header[i], i))
            {
                throw new OrderHistoryFormatException($"The header has the column \"{header[i]}\" twice.");
            }
        }

        var missing = RequiredColumns.Where(c => !columns.ContainsKey(c)).ToArray();
        if (missing.Length > 0)
        {
            throw new OrderHistoryFormatException(
                $"The header is missing: {string.Join(", ", missing)}. Found: {string.Join(", ", header)}. {ColumnHelp}");
        }

        return columns;
    }

    private static char DetectDelimiter(string headerLine)
    {
        char[] candidates = [',', ';', '\t'];
        return candidates.OrderByDescending(c => headerLine.Count(ch => ch == c)).First();
    }

    private static List<string> SplitCsvLine(string line, char delimiter, int lineNumber)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == delimiter)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        if (inQuotes)
        {
            throw new OrderHistoryFormatException($"line {lineNumber}: a quoted field is not closed.");
        }

        fields.Add(current.ToString());
        return fields;
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? JsonField(JsonElement element, string name) =>
        !TryGetProperty(element, name, out var value) ? null : value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.GetRawText(),
            JsonValueKind.Null => null,
            _ => value.GetRawText(),
        };

    private sealed record Row(string OrderId, string Product, Size Size, int WeightGrams, int Quantity, bool KeepUpright);

    /// <summary>Groups rows into orders, keeping first-seen order and giving repeated products distinct ids.</summary>
    private sealed class OrdersBuilder
    {
        private readonly List<string> _orderIds = [];
        private readonly Dictionary<string, List<Item>> _items = new(StringComparer.Ordinal);

        public void Add(Row row)
        {
            if (!_items.TryGetValue(row.OrderId, out var items))
            {
                items = [];
                _items.Add(row.OrderId, items);
                _orderIds.Add(row.OrderId);
            }

            var id = row.Product;
            for (var n = 2; items.Any(i => i.Id == id); n++)
            {
                id = $"{row.Product} ({n})";
            }

            items.Add(new Item(
                id,
                row.Product,
                row.Size,
                row.WeightGrams,
                row.Quantity,
                row.KeepUpright ? Orientation.KeepUpright : Orientation.Any));
        }

        public IReadOnlyList<HistoricalOrder> Build()
        {
            if (_orderIds.Count == 0)
            {
                throw new OrderHistoryFormatException($"The order history has no rows. {ColumnHelp}");
            }

            return _orderIds.Select(id => new HistoricalOrder(id, _items[id])).ToArray();
        }
    }
}
