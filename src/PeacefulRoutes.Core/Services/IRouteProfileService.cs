namespace PeacefulRoutes.Core.Services;

public interface IRouteProfileService
{
    IReadOnlyList<Models.RouteProfile> GetProfiles();
}
