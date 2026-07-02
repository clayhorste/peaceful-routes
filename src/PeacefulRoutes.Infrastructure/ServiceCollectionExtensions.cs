using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PeacefulRoutes.Core.Options;
using PeacefulRoutes.Core.Services;
using PeacefulRoutes.Infrastructure.GraphHopper;
using PeacefulRoutes.Infrastructure.Navigation;
using PeacefulRoutes.Infrastructure.Photon;
using PeacefulRoutes.Infrastructure.Routing;

namespace PeacefulRoutes.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPeacefulRoutesInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GraphHopperOptions>(configuration.GetSection(GraphHopperOptions.SectionName));
        services.Configure<PhotonOptions>(configuration.GetSection(PhotonOptions.SectionName));
        services.Configure<RoutingOptions>(configuration.GetSection(RoutingOptions.SectionName));

        services.AddHttpClient<IGraphHopperClient, GraphHopperClient>();
        services.AddHttpClient<IGeocodingService, PhotonGeocodingService>();

        services.AddSingleton<IRouteProfileService, RouteProfileService>();
        services.AddSingleton<INavigationDeepLinkService, NavigationDeepLinkService>();
        services.AddScoped<IPeacefulRouteService, PeacefulRouteService>();

        return services;
    }
}
