namespace PeacefulRoutes.Core.Options;

public sealed class NominatimOptions
{
    public const string SectionName = "Nominatim";

    public string BaseUrl { get; set; } = "https://nominatim.openstreetmap.org";
    public string UserAgent { get; set; } = "PeacefulRoutes/1.0";
    public string CountryCodes { get; set; } = "us";
}
