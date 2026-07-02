namespace PeacefulRoutes.Core.Models;

public sealed record RouteInput(
    LatLng Origin,
    LatLng Destination,
    RouteProfileId Profile = RouteProfileId.Peaceful,
    RouteWeighting? Weighting = null,
    DateTimeOffset? DepartureTime = null);
