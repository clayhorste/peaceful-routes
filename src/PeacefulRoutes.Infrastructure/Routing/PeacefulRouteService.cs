using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Core.Options;
using PeacefulRoutes.Core.Services;
using PeacefulRoutes.Infrastructure.GraphHopper;

namespace PeacefulRoutes.Infrastructure.Routing;

public sealed class PeacefulRouteService : IPeacefulRouteService
{
    private readonly IGraphHopperClient _graphHopperClient;
    private readonly INavigationDeepLinkService _deepLinkService;
    private readonly RoutingOptions _routingOptions;
    private readonly ILogger<PeacefulRouteService> _logger;

    public PeacefulRouteService(
        IGraphHopperClient graphHopperClient,
        INavigationDeepLinkService deepLinkService,
        IOptions<RoutingOptions> routingOptions,
        ILogger<PeacefulRouteService> logger)
    {
        _graphHopperClient = graphHopperClient;
        _deepLinkService = deepLinkService;
        _routingOptions = routingOptions.Value;
        _logger = logger;
    }

    public async Task<RouteResult> GetRouteAsync(RouteInput input, CancellationToken cancellationToken = default)
    {
        var path = await RouteWithUrbanCorridorAsync(
            input.Origin,
            input.Destination,
            input.Profile,
            input.Weighting,
            cancellationToken);
        return MapToRouteResult(input.Origin, input.Destination, path);
    }

    public async Task<RouteComparison> CompareRoutesAsync(RouteInput input, CancellationToken cancellationToken = default)
    {
        var weightedTask = RouteWithUrbanCorridorAsync(
            input.Origin,
            input.Destination,
            input.Profile,
            input.Weighting,
            cancellationToken);
        var fastestTask = _graphHopperClient.RouteAsync(
            input.Origin,
            input.Destination,
            RouteProfileId.Fastest,
            cancellationToken: cancellationToken);

        await Task.WhenAll(weightedTask, fastestTask);

        var weightedPath = await weightedTask;
        var fastestPath = await fastestTask;

        var weighted = MapToRouteResult(input.Origin, input.Destination, weightedPath);
        var fastest = MapToRouteResult(input.Origin, input.Destination, fastestPath);

        var metricsDiff = new MetricsComparison(
            Math.Round(weighted.Metrics.DistanceKm - fastest.Metrics.DistanceKm, 2),
            Math.Round(weighted.Metrics.DurationMin - fastest.Metrics.DurationMin, 1),
            Math.Round(weighted.Metrics.FreewayPercent - fastest.Metrics.FreewayPercent, 1),
            Math.Round(weighted.Metrics.RuralPercent - fastest.Metrics.RuralPercent, 1));

        return new RouteComparison(weighted, fastest, metricsDiff);
    }

    private async Task<GraphHopperPath> RouteWithUrbanCorridorAsync(
        LatLng origin,
        LatLng destination,
        RouteProfileId profile,
        RouteWeighting? weighting,
        CancellationToken cancellationToken)
    {
        if (profile == RouteProfileId.Fastest)
        {
            return await _graphHopperClient.RouteAsync(origin, destination, profile, cancellationToken: cancellationToken);
        }

        try
        {
            var baseline = await _graphHopperClient.RouteAsync(
                origin,
                destination,
                profile,
                weighting: weighting,
                cancellationToken: cancellationToken);
            var routePoints = ExtractRoutePoints(baseline);
            var corridorViaPoints = UrbanCorridorPlanner.BuildViaPoints(
                origin,
                destination,
                routePoints,
                _routingOptions.UrbanCorridorKm);

            if (corridorViaPoints.Count == 0)
            {
                return baseline;
            }

            return await _graphHopperClient.RouteAsync(
                origin,
                destination,
                profile,
                corridorViaPoints,
                weighting,
                cancellationToken);
        }
        catch (GraphHopperRoutingException ex) when (ex.IsOutOfBounds)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Peaceful routing failed for profile {Profile}; falling back to balanced.", profile);
            return await _graphHopperClient.RouteAsync(
                origin,
                destination,
                RouteProfileId.Balanced,
                weighting: weighting,
                cancellationToken: cancellationToken);
        }
    }

    private RouteResult MapToRouteResult(LatLng origin, LatLng destination, GraphHopperPath path)
    {
        var coordinates = path.Points?.Coordinates ?? [];
        var routePoints = ExtractRoutePoints(path);
        var geometry = new GeoJsonLineString("LineString", coordinates);
        var maneuvers = (path.Instructions ?? [])
            .Select(i => new Maneuver(i.Text ?? "Continue", i.Distance, (int)(i.Time / 1000)))
            .ToList();

        var metrics = RouteMetricsAnalyzer.Analyze(path);
        var deepLinks = _deepLinkService.BuildLinks(origin, destination, routePoints);

        return new RouteResult(
            Guid.NewGuid().ToString("N"),
            geometry,
            maneuvers,
            metrics,
            deepLinks);
    }

    private static List<LatLng> ExtractRoutePoints(GraphHopperPath path)
    {
        return (path.Points?.Coordinates ?? [])
            .Where(c => c.Count >= 2)
            .Select(c => new LatLng(c[1], c[0]))
            .ToList();
    }
}
