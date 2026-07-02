namespace PeacefulRoutes.Core.Models;

public sealed record RouteMetrics(
    double DistanceKm,
    double DurationMin,
    double FreewayPercent,
    double RuralPercent,
    double UrbanSurfacePercent,
    double StopGoProxyPercent);
