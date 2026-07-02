namespace PeacefulRoutes.Core.Models;

public sealed record RouteResult(
    string Id,
    GeoJsonLineString Geometry,
    IReadOnlyList<Maneuver> Maneuvers,
    RouteMetrics Metrics,
    NavigationDeepLinks DeepLinks);
