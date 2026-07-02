namespace PeacefulRoutes.Core.Models;

public sealed record RouteWeighting(
    double DistanceInfluence = 90,
    double Motorway = 0.05,
    double Trunk = 0.2,
    double Primary = 0.4,
    double SecondaryTertiary = 1.3,
    double Unclassified = 1.1,
    double ResidentialService = 0.6);
