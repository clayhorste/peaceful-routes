using System.Text.Json;
using System.Text.Json.Serialization;

namespace PeacefulRoutes.Infrastructure.GraphHopper;

internal sealed class GraphHopperRouteRequest
{
    [JsonPropertyName("points")]
    public List<double[]> Points { get; set; } = [];

    [JsonPropertyName("profile")]
    public string Profile { get; set; } = "car";

    [JsonPropertyName("points_encoded")]
    public bool PointsEncoded { get; set; }

    [JsonPropertyName("instructions")]
    public bool Instructions { get; set; } = true;

    [JsonPropertyName("calc_points")]
    public bool CalcPoints { get; set; } = true;

    [JsonPropertyName("details")]
    public List<string> Details { get; set; } = ["road_class", "street_name"];

    [JsonPropertyName("ch.disable")]
    public bool ChDisable { get; set; } = true;

    [JsonPropertyName("custom_model")]
    public JsonElement? CustomModel { get; set; }
}
