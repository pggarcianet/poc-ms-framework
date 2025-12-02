using System;
using System.Threading.Tasks;
using Tremp.Poc.MSAgentFramework.Entities;

namespace Tremp.Poc.MSAgentFramework.Services;

public interface IRideService
{
    Task<RideResult> RequestAsync(string pickup, string dropoff);
}

public class RideService : IRideService
{
    public Task<RideResult> RequestAsync(string pickup, string dropoff)
    {
        var random = new Random();

        var ride = new RideResult(
            RideId: $"TREMP-{Guid.NewGuid().ToString()[..6].ToUpper()}",
            Provider: random.Next(2) == 0 ? "Uber" : "Lyft",
            Driver: new[] { "John Smith", "Maria Garcia", "David Lee" }[random.Next(3)],
            Vehicle: new[] { "Tesla Model 3", "Ford Falcon", "Toyota Camry" }[random.Next(3)],
            EtaMinutes: random.Next(5, 15),
            EstimatedPrice: (decimal)(random.NextDouble() * 30 + 15)
        );

        return Task.FromResult(ride);
    }
}
