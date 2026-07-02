namespace PeacefulRoutes.Core.Options;

public sealed class RoutingOptions
{
    public const string SectionName = "Routing";

    /// <summary>Distance in km near origin/destination where freeway penalties are relaxed.</summary>
    public double UrbanCorridorKm { get; set; } = 5.0;

    /// <summary>Maximum via-waypoints inserted into navigation deep links.</summary>
    public int MaxDeepLinkWaypoints { get; set; } = 8;
}
