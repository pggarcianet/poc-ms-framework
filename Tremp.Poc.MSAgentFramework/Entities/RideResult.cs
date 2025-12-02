namespace Tremp.Poc.MSAgentFramework.Entities;

public record RideResult(
    string RideId,
    string Provider,
    string Driver,
    string Vehicle,
    int EtaMinutes,
    decimal EstimatedPrice);
