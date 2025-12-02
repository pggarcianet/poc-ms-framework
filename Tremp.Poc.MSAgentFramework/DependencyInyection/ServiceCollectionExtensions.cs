using Microsoft.Extensions.DependencyInjection;
using Tremp.Poc.MSAgentFramework.Agents;
using Tremp.Poc.MSAgentFramework.Services;

namespace Tremp.Poc.MSAgentFramework.DependencyInyection;

public static class ToolServiceRegistry
{
    public static ServiceProvider Build()
    {
        var services = new ServiceCollection();

        services.AddSingleton<ILocationService, LocationService>();
        services.AddSingleton<IRideService, RideService>();

        services.AddSingleton<RideTool>();

        return services.BuildServiceProvider();
    }
}
