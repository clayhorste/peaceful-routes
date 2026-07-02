using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PeacefulRoutes.Core.Options;
using PeacefulRoutes.Core.Services;
using PeacefulRoutes.Infrastructure.GraphHopper;
using PeacefulRoutes.Infrastructure.Navigation;
using PeacefulRoutes.Infrastructure.Nominatim;
using PeacefulRoutes.Infrastructure.Photon;
using PeacefulRoutes.Infrastructure.Routing;

namespace PeacefulRoutes.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPeacefulRoutesInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GraphHopperOptions>(configuration.GetSection(GraphHopperOptions.SectionName));
        services.Configure<PhotonOptions>(configuration.GetSection(PhotonOptions.SectionName));
        services.Configure<NominatimOptions>(configuration.GetSection(NominatimOptions.SectionName));
        services.Configure<GeocodingOptions>(configuration.GetSection(GeocodingOptions.SectionName));
        services.Configure<RoutingOptions>(configuration.GetSection(RoutingOptions.SectionName));

        services.AddHttpClient<IGraphHopperClient, GraphHopperClient>()
            .ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(120));

        var geocodingProvider = configuration["Geocoding:Provider"] ?? "Photon";
        if (string.Equals(geocodingProvider, "Nominatim", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IGeocodingService, NominatimGeocodingService>()
                .ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(20));
        }
        else
        {
            services.AddHttpClient<IGeocodingService, PhotonGeocodingService>()
                .ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(20));
        }

        services.AddSingleton<IRouteProfileService, RouteProfileService>();
        services.AddSingleton<INavigationDeepLinkService, NavigationDeepLinkService>();
        services.AddScoped<IPeacefulRouteService, PeacefulRouteService>();

        return services;
    }
}
