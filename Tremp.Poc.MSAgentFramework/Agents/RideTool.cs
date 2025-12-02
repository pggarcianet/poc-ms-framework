using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Tremp.Poc.MSAgentFramework.Services;

namespace Tremp.Poc.MSAgentFramework.Agents
{
    public class RideTool
    {
        private readonly ILocationService _locationService;
        private readonly IRideService _rideService;

        public RideTool(
        ILocationService locationService,
        IRideService rideService)
        {
            _locationService = locationService;
            _rideService = rideService;
        }

        [Description("Validates a pickup or drop-off location address. Always call this function to validate ANY location provided by the user, regardless of whether it seems incomplete or incorrect.")]
        public async Task<string> ValidateLocation(
            [Description("The location address to validate (e.g., '161 Ocean Drive Miami Beach')")] 
            string location)
        {
            Console.WriteLine("[TOOL CALL] ValidateLocation");
            Console.WriteLine($"Input: {location}");

            var result = await _locationService.ValidateAsync(location);

            if (!result.IsValid)
                return $"INVALID|{result.Error}";

            Console.WriteLine($"Valid: {result.DisplayName}");
            Console.WriteLine($"Coordinates: {result.Latitude}, {result.Longitude}");

            return $"VALID|{result.DisplayName}|{result.Latitude}|{result.Longitude}";
        }

        [Description("Requests a ride from pickup location to drop-off location using Uber or Lyft APIs. Both locations must have been validated using ValidateLocation first. Use the exact normalized addresses returned by ValidateLocation.")]
        public async Task<string> RequestRide(
            [Description("The validated pickup location address")]
            string pickupLocation,
            [Description("The validated drop-off location address")]
            string dropoffLocation)
        {
            Console.WriteLine("\n[TOOL CALL] RequestRide");

            var ride = await _rideService.RequestAsync(
                pickupLocation, dropoffLocation);

            Console.WriteLine($"Ride ID: {ride.RideId}");
            Console.WriteLine($"Driver: {ride.Driver}");
            Console.WriteLine($"Vehicle: {ride.Vehicle}");
            Console.WriteLine($"ETA: {ride.EtaMinutes} min");
            Console.WriteLine($"Estimated: ${ride.EstimatedPrice}");

            return $"SUCCESS|{ride.RideId}|{ride.Provider}|{ride.Driver}|{ride.Vehicle}|{ride.EtaMinutes}|${ride.EstimatedPrice}";
        }
    }
}
