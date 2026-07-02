using System.Text.Json;
using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Infrastructure.GraphHopper;

namespace PeacefulRoutes.Infrastructure.Routing;

internal static class RouteMetricsAnalyzer
{
    private static readonly HashSet<string> FreewayClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "MOTORWAY", "TRUNK"
    };

    private static readonly HashSet<string> RuralClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "SECONDARY", "TERTIARY", "UNCLASSIFIED", "TRACK"
    };

    private static readonly HashSet<string> UrbanSurfaceClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "PRIMARY", "RESIDENTIAL", "SERVICE", "LIVING_STREET"
    };

    private static readonly HashSet<string> StopGoClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "RESIDENTIAL", "SERVICE", "LIVING_STREET"
    };

    public static RouteMetrics Analyze(GraphHopperPath path)
    {
        var totalDistanceM = path.Distance;
        var durationMin = path.Time / 1000.0 / 60.0;
        var distanceKm = totalDistanceM / 1000.0;

        if (path.Details is null ||
            !path.Details.TryGetValue("road_class", out var roadClasses) ||
            roadClasses.Count == 0)
        {
            return new RouteMetrics(distanceKm, durationMin, 0, 0, 0, 0);
        }

        var segmentDistances = BuildSegmentDistances(path.Points?.Coordinates ?? []);
        var measuredDistanceM = segmentDistances.Sum();
        var distanceScale = measuredDistanceM > 0 ? totalDistanceM / measuredDistanceM : 1;

        double freewayM = 0, ruralM = 0, urbanM = 0, stopGoM = 0;
        foreach (var entry in roadClasses)
        {
            if (!TryParseRoadClassInterval(entry, out var start, out var end, out var roadClass))
            {
                continue;
            }

            var segmentM = SumSegmentDistance(segmentDistances, start, end) * distanceScale;
            if (FreewayClasses.Contains(roadClass))
            {
                freewayM += segmentM;
            }

            if (RuralClasses.Contains(roadClass))
            {
                ruralM += segmentM;
            }

            if (UrbanSurfaceClasses.Contains(roadClass))
            {
                urbanM += segmentM;
            }

            if (StopGoClasses.Contains(roadClass))
            {
                stopGoM += segmentM;
            }
        }

        var total = Math.Max(totalDistanceM, 1);
        return new RouteMetrics(
            Math.Round(distanceKm, 2),
            Math.Round(durationMin, 1),
            Math.Round(freewayM / total * 100, 1),
            Math.Round(ruralM / total * 100, 1),
            Math.Round(urbanM / total * 100, 1),
            Math.Round(stopGoM / total * 100, 1));
    }

    internal static bool TryParseRoadClassInterval(object entry, out int start, out int end, out string roadClass)
    {
        start = 0;
        end = 0;
        roadClass = string.Empty;

        if (entry is JsonElement element && element.ValueKind == JsonValueKind.Array && element.GetArrayLength() >= 3)
        {
            start = element[0].GetInt32();
            end = element[1].GetInt32();
            roadClass = element[2].GetString() ?? string.Empty;
            return end > start;
        }

        if (entry is IList<object?> list && list.Count >= 3)
        {
            start = Convert.ToInt32(list[0]);
            end = Convert.ToInt32(list[1]);
            roadClass = list[2]?.ToString() ?? string.Empty;
            return end > start;
        }

        return false;
    }

    private static double SumSegmentDistance(IReadOnlyList<double> segmentDistances, int startPoint, int endPoint)
    {
        if (segmentDistances.Count == 0 || endPoint <= startPoint)
        {
            return 0;
        }

        var segmentEnd = Math.Min(endPoint, segmentDistances.Count);
        double sum = 0;
        for (var i = startPoint; i < segmentEnd; i++)
        {
            sum += segmentDistances[i];
        }

        return sum;
    }

    private static List<double> BuildSegmentDistances(List<List<double>> coordinates)
    {
        var distances = new List<double>();
        for (var i = 1; i < coordinates.Count; i++)
        {
            distances.Add(HaversineMeters(coordinates[i - 1], coordinates[i]));
        }

        return distances;
    }

    private static double HaversineMeters(List<double> a, List<double> b)
    {
        const double earthRadiusM = 6371000;
        var lat1 = DegreesToRadians(a[1]);
        var lat2 = DegreesToRadians(b[1]);
        var dLat = DegreesToRadians(b[1] - a[1]);
        var dLon = DegreesToRadians(b[0] - a[0]);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * earthRadiusM * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
}
