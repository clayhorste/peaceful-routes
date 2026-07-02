using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Core.Profiles;
using PeacefulRoutes.Core.Services;

namespace PeacefulRoutes.Infrastructure.Routing;

public sealed class RouteProfileService : IRouteProfileService
{
    public IReadOnlyList<RouteProfile> GetProfiles() => RouteProfileRegistry.All;
}
