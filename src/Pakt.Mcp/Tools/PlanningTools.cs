using System.ComponentModel;

using ModelContextProtocol;
using ModelContextProtocol.Server;

using Pakt.Engine;
using Pakt.Planning;

namespace Pakt.Mcp.Tools;

[McpServerToolType]
public sealed class PlanningTools(BoxSetPlanner planner)
{
    /// <summary>Largest history file read from disk: 20 MB.</summary>
    internal const long MaxHistoryBytes = 20 * 1024 * 1024;

    internal const int MaxOrders = 20_000;

    internal const int MaxCandidates = 100;

    [McpServerTool(Name = "recommend_box_set", Title = "Recommend box sizes to stock", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads an order history and picks the boxCount box sizes that minimise the total chargeable weight " +
        "(max of desi and kg) over all orders, each order going into its cheapest chosen size. " +
        "Returns the sizes, which orders go into each, orders that fit nowhere, and the saving against currentBoxes if given. " +
        "History format, one row per product line: order_id, product, length_mm, width_mm, height_mm, weight_g (one unit), " +
        "optional quantity and keep_upright. CSV (comma, semicolon or tab) or JSON (array of row objects). " +
        "Without candidateBoxes, candidate sizes are generated from the orders.")]
    public RecommendBoxSetResult RecommendBoxSet(
        [Description("How many box sizes to keep in stock (k), 1 to 20.")] int boxCount,
        [Description("The order history as CSV or JSON text. Use either this or historyFile.")] string? history = null,
        [Description("Absolute path to a CSV or JSON order history file on this machine. Use either this or history.")] string? historyFile = null,
        [Description("Box sizes to choose from. Omit to let Pakt generate candidates from the orders.")] IReadOnlyList<BoxInput>? candidateBoxes = null,
        [Description("The seller's present box set, to report the saving against it. Optional.")] IReadOnlyList<BoxInput>? currentBoxes = null,
        [Description("Desi divisor. Default 3000.")] int divisor = 3000,
        [Description("Rounding of desi and kg: up_to_whole (default), up_to_half or none.")] RoundingInput rounding = RoundingInput.UpToWhole,
        [Description("Generated candidates only: inner sizes are rounded up to this many mm. Default 20.")] int gridStepMm = 20,
        [Description("Generated candidates only: assumed wall thickness in mm; outer = inner + 2 × wall. Default 5. Use the real board thickness if known.")] int wallMm = 5,
        [Description("Generated candidates only: at most this many candidate sizes. Default 30. More is slower.")] int maxCandidates = 30,
        [Description("Return each order's box, box count and chargeable weight. Default false (only orders grouped by box).")] bool includeOrderDetails = false)
    {
        var carrier = InputMapper.Carrier(divisor, rounding);
        if (boxCount is < 1 or > 20)
        {
            throw new McpException($"boxCount is {boxCount} but must be between 1 and 20.");
        }

        var orders = ReadOrders(history, historyFile);
        var notes = new List<string>();

        string candidateSource;
        IReadOnlyList<BoxType> candidates;
        if (candidateBoxes is { Count: > 0 })
        {
            if (candidateBoxes.Count > MaxCandidates)
            {
                throw new McpException($"candidateBoxes has {candidateBoxes.Count} sizes; at most {MaxCandidates} are accepted.");
            }

            candidateSource = "given";
            candidates = InputMapper.Boxes(candidateBoxes, "candidateBoxes");
        }
        else
        {
            if (gridStepMm is < 1 or > 500 || wallMm is < 0 or > 50 || maxCandidates is < 1 or > MaxCandidates)
            {
                throw new McpException(
                    $"Check the grid settings: gridStepMm must be 1–500 (got {gridStepMm}), wallMm 0–50 (got {wallMm}), " +
                    $"maxCandidates 1–{MaxCandidates} (got {maxCandidates}).");
            }

            candidateSource = "generated";
            candidates = CandidateGrid.Generate(orders, new CandidateGridOptions(gridStepMm, wallMm, maxCandidates));
            notes.Add($"Candidate sizes were generated from the orders with a {gridStepMm} mm grid and an assumed {wallMm} mm wall; " +
                "tare is unknown and counted as 0.");
        }

        if (boxCount >= candidates.Count)
        {
            notes.Add($"Only {candidates.Count} candidate sizes exist, so all of them were kept.");
        }

        var current = currentBoxes is { Count: > 0 } ? InputMapper.Boxes(currentBoxes, "currentBoxes") : null;

        BoxSetPlan plan;
        try
        {
            plan = planner.Plan(new BoxSetPlanRequest(orders, candidates, boxCount, carrier, current));
        }
        catch (ArgumentException ex)
        {
            throw new McpException(ex.Message);
        }

        var recommended = Summarise(plan.Recommended);
        if (plan.Recommended.UnfitOrderIds.Count > 0)
        {
            notes.Add($"{plan.Recommended.UnfitOrderIds.Count} orders fit in none of the recommended sizes; they are left out of the total.");
        }

        var ordersByBox = plan.Recommended.Boxes.ToDictionary(
            static b => b.Id,
            b => (IReadOnlyList<string>)plan.Recommended.Assignments
                .Where(a => a.BoxTypeId == b.Id)
                .Select(static a => a.OrderId)
                .ToArray());

        return new RecommendBoxSetResult(
            orders.Count,
            candidates.Count,
            candidateSource,
            recommended,
            plan.Current is null ? null : Summarise(plan.Current),
            plan.Savings is { } s
                ? new SavingsResult(s.ComparableOrders, s.CurrentChargeableWeight, s.RecommendedChargeableWeight, s.Saved, s.SavedPercent)
                : null,
            ordersByBox,
            includeOrderDetails
                ? plan.Recommended.Assignments.Select(static a => new OrderLine(a.OrderId, a.BoxTypeId, a.BoxesUsed, a.ChargeableWeight)).ToArray()
                : null,
            plan.Stats.PackCalls,
            (long)plan.Stats.Elapsed.TotalMilliseconds,
            notes);
    }

    private static IReadOnlyList<HistoricalOrder> ReadOrders(string? history, string? historyFile)
    {
        var hasText = !string.IsNullOrWhiteSpace(history);
        var hasFile = !string.IsNullOrWhiteSpace(historyFile);
        if (hasText == hasFile)
        {
            throw new McpException("Give the order history either as text in history or as a file path in historyFile (exactly one of them).");
        }

        var text = hasText ? history! : ReadFile(historyFile!.Trim());
        IReadOnlyList<HistoricalOrder> orders;
        try
        {
            orders = OrderHistoryReader.Parse(text);
        }
        catch (OrderHistoryFormatException ex)
        {
            throw new McpException(ex.Message);
        }

        if (orders.Count > MaxOrders)
        {
            throw new McpException($"The history has {orders.Count} orders; at most {MaxOrders} are accepted. Use a shorter period.");
        }

        return orders;
    }

    private static string ReadFile(string path)
    {
        if (!Path.IsPathFullyQualified(path))
        {
            throw new McpException($"historyFile \"{path}\" is not an absolute path. Give the full path, e.g. /home/me/orders.csv or C:\\data\\orders.csv.");
        }

        var info = new FileInfo(path);
        if (!info.Exists)
        {
            throw new McpException($"historyFile \"{path}\" does not exist. Check the path, or pass the content in history instead.");
        }

        if (info.Length > MaxHistoryBytes)
        {
            throw new McpException($"historyFile is {info.Length / (1024 * 1024)} MB; at most {MaxHistoryBytes / (1024 * 1024)} MB is read.");
        }

        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new McpException($"historyFile \"{path}\" could not be read: {ex.Message}");
        }
    }

    private static SetSummary Summarise(BoxSetEvaluation evaluation) => new(
        evaluation.TotalChargeableWeight,
        evaluation.Assignments.Count - evaluation.UnfitOrderIds.Count,
        evaluation.UnfitOrderIds,
        evaluation.Boxes.Select(b =>
        {
            var assigned = evaluation.Assignments.Where(a => a.BoxTypeId == b.Id).ToArray();
            return new SelectedBox(
                b.Id,
                InputMapper.Format(b.Inner),
                InputMapper.Format(b.Outer),
                assigned.Length,
                assigned.Sum(static a => a.ChargeableWeight));
        }).ToArray());
}
