namespace PeacefulRoutes.Core.Models;

public sealed record GeoJsonLineString(
    string Type,
    IReadOnlyList<IReadOnlyList<double>> Coordinates);
