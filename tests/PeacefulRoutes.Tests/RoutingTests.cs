using System.Text.Json;
using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Core.Profiles;
using PeacefulRoutes.Infrastructure.GraphHopper;
using PeacefulRoutes.Infrastructure.Navigation;
using PeacefulRoutes.Infrastructure.Routing;

namespace PeacefulRoutes.Tests;

public class CustomModelBuilderTests
{
    [Fact]
    public void Build_includes_motorway_multiplier()
    {
        using var model = CustomModelBuilder.Build(new RouteWeighting(Motorway: 0.05));
        var json = model.RootElement.GetRawText();
        Assert.Contains("MOTORWAY", json);
        Assert.Contains("0.05", json);
    }
}

public class RouteProfileRegistryTests
{
    [Theory]
    [InlineData(RouteProfileId.Peaceful)]
    [InlineData(RouteProfileId.Balanced)]
    [InlineData(RouteProfileId.Fastest)]
    public void GetGraphHopperProfile_uses_default_car_profile(RouteProfileId profile)
    {
        Assert.Equal("car", RouteProfileRegistry.GetGraphHopperProfile(profile));
    }
}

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
    public void BuildLinks_uses_unified_apple_directions_url_with_waypoints()
    {
        var service = new NavigationDeepLinkService(Microsoft.Extensions.Options.Options.Create(new Core.Options.RoutingOptions()));
        var origin = new LatLng(45.5, -122.6);
        var destination = new LatLng(44.0, -121.3);
        var via = new[]
        {
            origin,
            new LatLng(45.0, -122.0),
            new LatLng(44.5, -121.8),
            destination,
        };

        var links = service.BuildLinks(origin, destination, via);

        Assert.Contains("https://maps.apple.com/directions?", links.AppleMaps);
        Assert.Contains("source=45.5,-122.6", links.AppleMaps);
        Assert.Contains("destination=44,-121.3", links.AppleMaps);
        Assert.Contains("mode=driving", links.AppleMaps);
        Assert.Contains("waypoint=45,-122", links.AppleMaps);
        Assert.Contains("waypoint=44.5,-121.8", links.AppleMaps);
        Assert.DoesNotContain("saddr=", links.AppleMaps);
        Assert.DoesNotContain("daddr=", links.AppleMaps);
        Assert.Contains("google.com/maps", links.GoogleMaps);
    }

    [Fact]
    public void GetInteriorPoints_excludes_route_endpoints()
    {
        var origin = new LatLng(1, 1);
        var destination = new LatLng(3, 3);
        var points = new[] { origin, new LatLng(2, 2), destination };

        var interior = NavigationDeepLinkService.GetInteriorPoints(points);

        Assert.Single(interior);
        Assert.Equal(2, interior[0].Latitude);
    }
}

public class RouteMetricsAnalyzerTests
{
    [Fact]
    public void TryParseRoadClassInterval_parses_json_array()
    {
        using var doc = JsonDocument.Parse("[0, 22, \"secondary\"]");
        Assert.True(RouteMetricsAnalyzer.TryParseRoadClassInterval(doc.RootElement, out var start, out var end, out var roadClass));
        Assert.Equal(0, start);
        Assert.Equal(22, end);
        Assert.Equal("secondary", roadClass);
    }

    [Fact]
    public void Analyze_computes_road_class_percentages_from_intervals()
    {
        var path = JsonSerializer.Deserialize<GraphHopperPath>("""
            {
              "distance": 3000,
              "time": 180000,
              "points": {
                "coordinates": [
                  [-84.0, 33.0],
                  [-84.0, 33.01],
                  [-84.0, 33.02],
                  [-84.0, 33.03]
                ]
              },
              "details": {
                "road_class": [
                  [0, 2, "motorway"],
                  [2, 3, "secondary"]
                ]
              }
            }
            """)!;

        var metrics = RouteMetricsAnalyzer.Analyze(path);

        Assert.True(metrics.FreewayPercent > 0);
        Assert.True(metrics.RuralPercent > 0);
        Assert.InRange(metrics.FreewayPercent + metrics.RuralPercent, 90, 110);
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
