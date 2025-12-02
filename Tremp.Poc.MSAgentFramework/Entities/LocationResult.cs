namespace Tremp.Poc.MSAgentFramework.Entities;

public record LocationResult(
    bool IsValid,
    string DisplayName,
    decimal Latitude,
    decimal Longitude,
    string Error);
