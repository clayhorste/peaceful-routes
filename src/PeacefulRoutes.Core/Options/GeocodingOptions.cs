namespace PeacefulRoutes.Core.Options;

public sealed class GeocodingOptions
{
    public const string SectionName = "Geocoding";

    /// <summary>Photon (self-hosted) or Nominatim (HTTP API).</summary>
    public string Provider { get; set; } = "Photon";
}
