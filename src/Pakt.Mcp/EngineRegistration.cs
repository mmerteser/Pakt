using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using ModelContextProtocol;

using Pakt.Engine;
using Pakt.Planning;

namespace Pakt.Mcp;

public static class EngineRegistration
{
    /// <summary>Registers the packing engine and the planner. The one place that decides which <see cref="IPacker"/> runs.</summary>
    public static IServiceCollection AddPaktEngine(this IServiceCollection services)
    {
        services.TryAddSingleton<IPacker, PendingPacker>();
        services.TryAddSingleton<BoxSetPlanner>();
        return services;
    }

    // TODO: replace with the engine's IPacker once it is on main.
    private sealed class PendingPacker : IPacker
    {
        public PackResult Pack(PackRequest request) =>
            throw new McpException("The packing engine is not part of this build yet; only calculate_desi works.");
    }
}
