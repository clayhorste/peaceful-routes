using System.Globalization;
using Microsoft.Extensions.Options;
using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Core.Options;
using PeacefulRoutes.Core.Services;

namespace PeacefulRoutes.Infrastructure.Navigation;

public sealed class NavigationDeepLinkService : INavigationDeepLinkService
{
    private readonly RoutingOptions _options;

    public NavigationDeepLinkService(IOptions<RoutingOptions> options)
    {
        _options = options.Value;
    }

    public NavigationDeepLinks BuildLinks(LatLng origin, LatLng destination, IReadOnlyList<LatLng> viaPoints)
    {
        var interiorPoints = GetInteriorPoints(viaPoints);
        var selectedWaypoints = SelectWaypoints(interiorPoints, _options.MaxDeepLinkWaypoints);

        var appleMaps = BuildAppleMapsLink(origin, destination, selectedWaypoints);
        var googleMaps = BuildGoogleMapsLink(origin, destination, selectedWaypoints);

        return new NavigationDeepLinks(appleMaps, googleMaps);
    }

    public static IReadOnlyList<LatLng> SelectWaypoints(IReadOnlyList<LatLng> points, int maxCount)
    {
        if (points.Count <= maxCount)
        {
            return points;
        }

        if (maxCount <= 0)
        {
            return [];
        }

        var result = new List<LatLng>(maxCount);
        var step = (double)(points.Count - 1) / (maxCount - 1);
        for (var i = 0; i < maxCount; i++)
        {
            var index = (int)Math.Round(i * step);
            index = Math.Clamp(index, 0, points.Count - 1);
            result.Add(points[index]);
        }

        return result;
    }

    internal static IReadOnlyList<LatLng> GetInteriorPoints(IReadOnlyList<LatLng> points) =>
        points.Count > 2 ? points.Skip(1).Take(points.Count - 2).ToList() : [];

    private static string BuildAppleMapsLink(LatLng origin, LatLng destination, IReadOnlyList<LatLng> viaPoints)
    {
        // Unified Map URLs (iOS 18.4+): https://developer.apple.com/documentation/mapkit/unified-map-urls
        var queryParts = new List<string>
        {
            $"source={FormatCoordinate(origin)}",
            $"destination={FormatCoordinate(destination)}",
            "mode=driving",
        };

        foreach (var point in viaPoints)
        {
            queryParts.Add($"waypoint={FormatCoordinate(point)}");
        }

        return "https://maps.apple.com/directions?" + string.Join("&", queryParts);
    }

    private static string BuildGoogleMapsLink(LatLng origin, LatLng destination, IReadOnlyList<LatLng> viaPoints)
    {
        var query = new List<string>
        {
            "api=1",
            $"origin={FormatCoordinate(origin)}",
            $"destination={FormatCoordinate(destination)}",
            "travelmode=driving",
        };

        if (viaPoints.Count > 0)
        {
            var waypoints = string.Join("|", viaPoints.Select(FormatCoordinate));
            query.Add($"waypoints={Uri.EscapeDataString(waypoints)}");
        }

        return "https://www.google.com/maps/dir/?" + string.Join("&", query);
    }

    private static string FormatCoordinate(LatLng point) =>
        $"{point.Latitude.ToString(CultureInfo.InvariantCulture)},{point.Longitude.ToString(CultureInfo.InvariantCulture)}";
}
