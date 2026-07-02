using PeacefulRoutes.Core.Models;

namespace PeacefulRoutes.Infrastructure.Routing;

public static class UrbanCorridorPlanner
{
    public static IReadOnlyList<LatLng> BuildViaPoints(
        LatLng origin,
        LatLng destination,
        IReadOnlyList<LatLng> routePoints,
        double corridorKm)
    {
        if (routePoints.Count < 2 || corridorKm <= 0)
        {
            return [];
        }

        var cumulative = BuildCumulativeDistances(routePoints);
        var totalKm = cumulative[^1] / 1000.0;
        if (totalKm <= corridorKm * 2)
        {
            return [];
        }

        var startBoundaryKm = corridorKm;
        var endBoundaryKm = totalKm - corridorKm;

        var startPoint = InterpolateAtDistance(routePoints, cumulative, startBoundaryKm * 1000);
        var endPoint = InterpolateAtDistance(routePoints, cumulative, endBoundaryKm * 1000);

        return [startPoint, endPoint];
    }

    private static List<double> BuildCumulativeDistances(IReadOnlyList<LatLng> points)
    {
        var cumulative = new List<double> { 0 };
        for (var i = 1; i < points.Count; i++)
        {
            cumulative.Add(cumulative[^1] + HaversineMeters(points[i - 1], points[i]));
        }

        return cumulative;
    }

    private static LatLng InterpolateAtDistance(IReadOnlyList<LatLng> points, List<double> cumulative, double targetM)
    {
        for (var i = 1; i < cumulative.Count; i++)
        {
            if (cumulative[i] >= targetM)
            {
                var span = cumulative[i] - cumulative[i - 1];
                var ratio = span <= 0 ? 0 : (targetM - cumulative[i - 1]) / span;
                var lat = points[i - 1].Latitude + (points[i].Latitude - points[i - 1].Latitude) * ratio;
                var lon = points[i - 1].Longitude + (points[i].Longitude - points[i - 1].Longitude) * ratio;
                return new LatLng(lat, lon);
            }
        }

        return points[^1];
    }

    private static double HaversineMeters(LatLng a, LatLng b)
    {
        const double earthRadiusM = 6371000;
        var lat1 = DegreesToRadians(a.Latitude);
        var lat2 = DegreesToRadians(b.Latitude);
        var dLat = DegreesToRadians(b.Latitude - a.Latitude);
        var dLon = DegreesToRadians(b.Longitude - a.Longitude);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * earthRadiusM * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
}
