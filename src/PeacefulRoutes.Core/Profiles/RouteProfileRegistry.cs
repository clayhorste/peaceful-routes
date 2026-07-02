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

    public static string GetGraphHopperProfile(RouteProfileId profile) => "car";

    public static JsonDocument GetCustomModel(RouteProfileId profile) =>
        CustomModelBuilder.Build(CustomModelBuilder.GetDefaults(profile));
}
