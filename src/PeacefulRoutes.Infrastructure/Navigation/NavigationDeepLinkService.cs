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
        var selectedWaypoints = SelectWaypoints(viaPoints, _options.MaxDeepLinkWaypoints);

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

    private static string BuildAppleMapsLink(LatLng origin, LatLng destination, IReadOnlyList<LatLng> viaPoints)
    {
        var builder = new UriBuilder("https://maps.apple.com/")
        {
            Query = $"saddr={Format(origin)}&daddr={Format(destination)}"
        };

        if (viaPoints.Count > 0)
        {
            var waypointQuery = string.Join("+to:", viaPoints.Select(Format));
            builder.Query += $"&dirflg=d&waypoints={Uri.EscapeDataString(waypointQuery)}";
        }

        return builder.Uri.ToString();
    }

    private static string BuildGoogleMapsLink(LatLng origin, LatLng destination, IReadOnlyList<LatLng> viaPoints)
    {
        var query = new List<string>
        {
            "api=1",
            $"origin={Format(origin)}",
            $"destination={Format(destination)}",
            "travelmode=driving"
        };

        if (viaPoints.Count > 0)
        {
            var waypoints = string.Join("|", viaPoints.Select(Format));
            query.Add($"waypoints={Uri.EscapeDataString(waypoints)}");
        }

        return "https://www.google.com/maps/dir/?" + string.Join("&", query);
    }

    private static string Format(LatLng point) =>
        $"{point.Latitude.ToString(CultureInfo.InvariantCulture)},{point.Longitude.ToString(CultureInfo.InvariantCulture)}";
}
