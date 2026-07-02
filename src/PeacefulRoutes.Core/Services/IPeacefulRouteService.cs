namespace PeacefulRoutes.Core.Services;

public interface IPeacefulRouteService
{
    Task<Models.RouteResult> GetRouteAsync(Models.RouteInput input, CancellationToken cancellationToken = default);

    Task<Models.RouteComparison> CompareRoutesAsync(Models.RouteInput input, CancellationToken cancellationToken = default);
}
