using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Core.Services;

namespace PeacefulRoutes.Functions.GraphQL;

public sealed class Query
{
    public IReadOnlyList<RouteProfile> GetProfiles([Service] IRouteProfileService profileService) =>
        profileService.GetProfiles();

    public async Task<IReadOnlyList<GeocodeResult>> GeocodeSearch(
        string query,
        int limit,
        [Service] IGeocodingService geocodingService,
        CancellationToken cancellationToken) =>
        await geocodingService.SearchAsync(query, limit, cancellationToken);

    public async Task<RouteResult> PeacefulRoute(
        RouteInput input,
        [Service] IPeacefulRouteService routeService,
        CancellationToken cancellationToken) =>
        await routeService.GetRouteAsync(input, cancellationToken);

    public async Task<RouteComparison> RouteComparison(
        RouteInput input,
        [Service] IPeacefulRouteService routeService,
        CancellationToken cancellationToken) =>
        await routeService.CompareRoutesAsync(input, cancellationToken);
}
