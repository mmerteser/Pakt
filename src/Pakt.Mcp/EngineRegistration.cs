using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Pakt.Engine;
using Pakt.Planning;

namespace Pakt.Mcp;

public static class EngineRegistration
{
    /// <summary>Registers the packing engine and the planner. The one place that decides which <see cref="IPacker"/> runs.</summary>
    public static IServiceCollection AddPaktEngine(this IServiceCollection services)
    {
        // The engine's Packer is stateless, thread-safe and deterministic, so one instance serves every call.
        services.TryAddSingleton<IPacker, Packer>();
        // Because Packer is thread-safe, the planner may pack several orders at once.
        services.TryAddSingleton(static sp => new BoxSetPlanner(
            sp.GetRequiredService<IPacker>(),
            new PlannerOptions(MaxDegreeOfParallelism: Environment.ProcessorCount)));
        return services;
    }
}
