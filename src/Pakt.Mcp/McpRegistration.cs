using Microsoft.Extensions.DependencyInjection;

using Pakt.Mcp.Prompts;
using Pakt.Mcp.Resources;
using Pakt.Mcp.Tools;

namespace Pakt.Mcp;

public static class McpRegistration
{
    /// <summary>Adds Pakt's tools, resources and prompts to an MCP server.</summary>
    public static IMcpServerBuilder WithPaktCapabilities(this IMcpServerBuilder builder) =>
        builder
            .WithTools<DesiTools>(Json.Options)
            .WithTools<PackingTools>(Json.Options)
            .WithTools<PlanningTools>(Json.Options)
            .WithResources<SampleBoxResources>()
            .WithPrompts<AnalysisPrompts>()
            .WithRequestFilters(static filters => filters.AddCallToolFilter(ArgumentErrorFilter.Create));
}
