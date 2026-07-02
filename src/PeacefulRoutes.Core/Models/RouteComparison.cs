namespace PeacefulRoutes.Core.Models;

public sealed record RouteComparison(
    RouteResult Peaceful,
    RouteResult Fastest,
    MetricsComparison MetricsDiff);
