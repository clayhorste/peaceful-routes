namespace PeacefulRoutes.Core.Options;

public sealed class PhotonOptions
{
    public const string SectionName = "Photon";

    public string BaseUrl { get; set; } = "http://localhost:2322";
}
