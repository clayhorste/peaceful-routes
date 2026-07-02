using System.Text.Json;
using PeacefulRoutes.Core.Models;

namespace PeacefulRoutes.Core.Profiles;

public static class RouteProfileRegistry
{
    public static IReadOnlyList<RouteProfile> All { get; } =
    [
        new(RouteProfileId.Peaceful, "Peaceful", "Avoids freeways and crowded urban roads; prefers rural highways."),
        new(RouteProfileId.Balanced, "Balanced", "Moderate highway avoidance with reasonable travel time."),
        new(RouteProfileId.Fastest, "Fastest", "Standard fastest-time routing for comparison.")
    ];

    public static string GetGraphHopperProfile(RouteProfileId profile) => profile switch
    {
        RouteProfileId.Peaceful => "peaceful_car",
        RouteProfileId.Balanced => "balanced_car",
        RouteProfileId.Fastest => "car",
        _ => "car"
    };

    public static JsonDocument GetCustomModel(RouteProfileId profile) => profile switch
    {
        RouteProfileId.Peaceful => PeacefulCustomModel,
        RouteProfileId.Balanced => BalancedCustomModel,
        RouteProfileId.Fastest => FastestCustomModel,
        _ => FastestCustomModel
    };

    private static readonly JsonDocument PeacefulCustomModel = JsonDocument.Parse("""
        {
          "distance_influence": 90,
          "priority": [
            { "if": "road_class == MOTORWAY", "multiply_by": "0.05" },
            { "if": "road_class == TRUNK", "multiply_by": "0.2" },
            { "if": "road_class == PRIMARY", "multiply_by": "0.4" },
            { "if": "road_class == SECONDARY || road_class == TERTIARY", "multiply_by": "1.3" },
            { "if": "road_class == UNCLASSIFIED", "multiply_by": "1.1" },
            { "if": "road_class == RESIDENTIAL || road_class == SERVICE", "multiply_by": "0.6" }
          ]
        }
        """);

    private static readonly JsonDocument BalancedCustomModel = JsonDocument.Parse("""
        {
          "distance_influence": 70,
          "priority": [
            { "if": "road_class == MOTORWAY", "multiply_by": "0.4" },
            { "if": "road_class == TRUNK", "multiply_by": "0.6" },
            { "if": "road_class == PRIMARY", "multiply_by": "0.8" },
            { "if": "road_class == SECONDARY || road_class == TERTIARY", "multiply_by": "1.1" }
          ]
        }
        """);

    private static readonly JsonDocument FastestCustomModel = JsonDocument.Parse("""
        {
          "distance_influence": 70
        }
        """);
}
