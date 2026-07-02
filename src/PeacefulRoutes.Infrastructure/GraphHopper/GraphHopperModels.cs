using System.Text.Json.Serialization;

namespace PeacefulRoutes.Infrastructure.GraphHopper;

public sealed class GraphHopperRouteResponse
{
    [JsonPropertyName("paths")]
    public List<GraphHopperPath>? Paths { get; set; }
}

public sealed class GraphHopperPath
{
    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("time")]
    public long Time { get; set; }

    [JsonPropertyName("points")]
    public GraphHopperPoints? Points { get; set; }

    [JsonPropertyName("points_encoded")]
    public bool PointsEncoded { get; set; }

    [JsonPropertyName("instructions")]
    public List<GraphHopperInstruction>? Instructions { get; set; }

    [JsonPropertyName("details")]
    public Dictionary<string, List<object>>? Details { get; set; }
}

public sealed class GraphHopperPoints
{
    [JsonPropertyName("coordinates")]
    public List<List<double>>? Coordinates { get; set; }
}

public sealed class GraphHopperInstruction
{
    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("time")]
    public long Time { get; set; }

    [JsonPropertyName("interval")]
    public List<int>? Interval { get; set; }
}
