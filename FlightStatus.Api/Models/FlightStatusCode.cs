namespace FlightStatus.Api.Models;

/// <summary>
/// Unified flight status, per spec.md §1.1. Both providers' native status
/// vocabularies are normalised into this single enum.
/// </summary>
public enum FlightStatusCode
{
    OnTime,
    Delayed,
    Cancelled,
    Diverted,
    Unknown
}
