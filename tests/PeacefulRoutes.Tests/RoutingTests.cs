using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Infrastructure.Navigation;
using PeacefulRoutes.Infrastructure.Routing;

namespace PeacefulRoutes.Tests;

public class NavigationDeepLinkServiceTests
{
    [Fact]
    public void SelectWaypoints_downsamples_large_route()
    {
        var points = Enumerable.Range(0, 100)
            .Select(i => new LatLng(45 + i * 0.001, -122 + i * 0.001))
            .ToList();

        var selected = NavigationDeepLinkService.SelectWaypoints(points, 8);

        Assert.Equal(8, selected.Count);
    }

    [Fact]
    public void BuildLinks_includes_google_and_apple_urls()
    {
        var service = new NavigationDeepLinkService(Microsoft.Extensions.Options.Options.Create(new Core.Options.RoutingOptions()));
        var origin = new LatLng(45.5, -122.6);
        var destination = new LatLng(44.0, -121.3);
        var via = new[] { new LatLng(45.0, -122.0) };

        var links = service.BuildLinks(origin, destination, via);

        Assert.Contains("maps.apple.com", links.AppleMaps);
        Assert.Contains("google.com/maps", links.GoogleMaps);
    }
}

public class UrbanCorridorPlannerTests
{
    [Fact]
    public void BuildViaPoints_returns_boundary_points_for_long_routes()
    {
        var origin = new LatLng(45.0, -122.0);
        var destination = new LatLng(44.0, -121.0);
        var routePoints = Enumerable.Range(0, 200)
            .Select(i => new LatLng(45.0 - i * 0.005, -122.0 + i * 0.005))
            .ToList();

        var viaPoints = UrbanCorridorPlanner.BuildViaPoints(origin, destination, routePoints, 5);

        Assert.Equal(2, viaPoints.Count);
    }

    [Fact]
    public void BuildViaPoints_skips_short_routes()
    {
        var origin = new LatLng(45.0, -122.0);
        var destination = new LatLng(44.99, -121.99);
        var routePoints = new[] { origin, destination };

        var viaPoints = UrbanCorridorPlanner.BuildViaPoints(origin, destination, routePoints, 5);

        Assert.Empty(viaPoints);
    }
}
