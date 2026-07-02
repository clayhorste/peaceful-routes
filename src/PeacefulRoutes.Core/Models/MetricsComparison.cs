namespace PeacefulRoutes.Core.Models;

public sealed record MetricsComparison(
    double ExtraDistanceKm,
    double ExtraDurationMin,
    double FreewayPercentDelta,
    double RuralPercentDelta);
