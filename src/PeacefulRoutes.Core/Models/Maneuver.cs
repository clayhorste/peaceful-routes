namespace PeacefulRoutes.Core.Models;

public sealed record Maneuver(
    string Instruction,
    double DistanceM,
    int? TimeSec = null,
    LatLng? Location = null);
