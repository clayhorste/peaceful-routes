namespace PeacefulRoutes.Core.Options;

public sealed class GraphHopperOptions
{
    public const string SectionName = "GraphHopper";

    public string BaseUrl { get; set; } = "http://localhost:8989";
}
