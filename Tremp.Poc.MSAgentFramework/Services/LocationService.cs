using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Tremp.Poc.MSAgentFramework.Entities;

namespace Tremp.Poc.MSAgentFramework.Services;

public interface ILocationService
{
    Task<LocationResult> ValidateAsync(string address);
}

public class LocationService : ILocationService
{
    private static readonly Dictionary<string, (string name, decimal lat, decimal lon)> _locations =
        new()
        {
            ["miami beach"] = ("Miami Beach, FL", 25.7907m, -80.1300m),
            ["new york"] = ("New York, NY", 40.7128m, -74.0060m),
            ["lakewood"] = ("Lakewood, NJ", 40.0979m, -74.2176m),
            ["los angeles"] = ("Los Angeles, CA", 34.0522m, -118.2437m)
        };

    public Task<LocationResult> ValidateAsync(string address)
    {
        var key = _locations.Keys.FirstOrDefault(x =>
            address.Contains(x, System.StringComparison.CurrentCultureIgnoreCase));

        if (key is null)
        {
            return Task.FromResult(new LocationResult(
                false, "", 0, 0, "Location not supported"));
        }

        var loc = _locations[key];

        return Task.FromResult(new LocationResult(
            true, loc.name, loc.lat, loc.lon, null));
    }
}
