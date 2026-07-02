namespace PeacefulRoutes.Core.Models;

public sealed record GeocodeResult(
    string Label,
    LatLng Location,
    string? City = null,
    string? State = null);
