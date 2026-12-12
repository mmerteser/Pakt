using Pakt.Engine;

namespace Pakt.Planning;

/// <summary>A past order: its id and the product lines that were shipped together.</summary>
public sealed record HistoricalOrder(string OrderId, IReadOnlyList<Item> Items)
{
    /// <summary>Number of physical units in the order.</summary>
    public int UnitCount => Items.Sum(static i => i.Quantity);
}
