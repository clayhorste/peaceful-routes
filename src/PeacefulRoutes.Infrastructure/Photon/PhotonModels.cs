using System.Text.Json.Serialization;

namespace PeacefulRoutes.Infrastructure.Photon;

internal sealed class PhotonResponse
{
    [JsonPropertyName("features")]
    public List<PhotonFeature>? Features { get; set; }
}

internal sealed class PhotonFeature
{
    [JsonPropertyName("properties")]
    public PhotonProperties? Properties { get; set; }

    [JsonPropertyName("geometry")]
    public PhotonGeometry? Geometry { get; set; }
}

internal sealed class PhotonProperties
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("street")]
    public string? Street { get; set; }

    [JsonPropertyName("housenumber")]
    public string? HouseNumber { get; set; }
}

internal sealed class PhotonGeometry
{
    [JsonPropertyName("coordinates")]
    public List<double>? Coordinates { get; set; }
}
