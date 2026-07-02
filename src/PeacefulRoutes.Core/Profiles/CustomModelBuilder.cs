using System.Text.Json;
using PeacefulRoutes.Core.Models;

namespace PeacefulRoutes.Core.Profiles;

public static class CustomModelBuilder
{
    public static RouteWeighting GetDefaults(RouteProfileId profile) => profile switch
    {
        RouteProfileId.Peaceful => new RouteWeighting(),
        RouteProfileId.Balanced => new RouteWeighting(
            DistanceInfluence: 70,
            Motorway: 0.4,
            Trunk: 0.6,
            Primary: 0.8,
            SecondaryTertiary: 1.1,
            Unclassified: 1.0,
            ResidentialService: 0.9),
        RouteProfileId.Fastest => new RouteWeighting(
            DistanceInfluence: 70,
            Motorway: 1.0,
            Trunk: 1.0,
            Primary: 1.0,
            SecondaryTertiary: 1.0,
            Unclassified: 1.0,
            ResidentialService: 1.0),
        _ => new RouteWeighting()
    };

    public static RouteWeighting Resolve(RouteProfileId profile, RouteWeighting? overrides)
    {
        var defaults = GetDefaults(profile);
        if (overrides is null)
        {
            return defaults;
        }

        return defaults with
        {
            DistanceInfluence = overrides.DistanceInfluence,
            Motorway = overrides.Motorway,
            Trunk = overrides.Trunk,
            Primary = overrides.Primary,
            SecondaryTertiary = overrides.SecondaryTertiary,
            Unclassified = overrides.Unclassified,
            ResidentialService = overrides.ResidentialService
        };
    }

    public static JsonDocument Build(RouteWeighting weighting) => JsonDocument.Parse($$"""
        {
          "distance_influence": {{weighting.DistanceInfluence.ToString(System.Globalization.CultureInfo.InvariantCulture)}},
          "priority": [
            { "if": "road_class == MOTORWAY", "multiply_by": "{{weighting.Motorway.ToString(System.Globalization.CultureInfo.InvariantCulture)}}" },
            { "if": "road_class == TRUNK", "multiply_by": "{{weighting.Trunk.ToString(System.Globalization.CultureInfo.InvariantCulture)}}" },
            { "if": "road_class == PRIMARY", "multiply_by": "{{weighting.Primary.ToString(System.Globalization.CultureInfo.InvariantCulture)}}" },
            { "if": "road_class == SECONDARY || road_class == TERTIARY", "multiply_by": "{{weighting.SecondaryTertiary.ToString(System.Globalization.CultureInfo.InvariantCulture)}}" },
            { "if": "road_class == UNCLASSIFIED", "multiply_by": "{{weighting.Unclassified.ToString(System.Globalization.CultureInfo.InvariantCulture)}}" },
            { "if": "road_class == RESIDENTIAL || road_class == SERVICE", "multiply_by": "{{weighting.ResidentialService.ToString(System.Globalization.CultureInfo.InvariantCulture)}}" }
          ]
        }
        """);
}
