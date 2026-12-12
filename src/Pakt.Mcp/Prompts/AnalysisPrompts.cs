using System.ComponentModel;

using Microsoft.Extensions.AI;

using ModelContextProtocol.Server;

namespace Pakt.Mcp.Prompts;

[McpServerPromptType]
public sealed class AnalysisPrompts
{
    [McpServerPrompt(Name = "shipping_cost_analysis", Title = Texts.AnalysisPromptTitle)]
    [Description("Walks through a shipping cost analysis: which box sizes to stock, what each order would cost and the saving against the current boxes.")]
    public static ChatMessage ShippingCostAnalysis(
        [Description("Path to an order history file (CSV or JSON), or the history pasted as text. Optional; the model asks if missing.")]
        string? history = null,
        [Description("How many box sizes to stock. Default 4.")] int boxCount = 4,
        [Description("Desi divisor. Default 3000.")] int divisor = 3000) =>
        new(ChatRole.User, Texts.AnalysisPrompt(history, boxCount, divisor));
}
