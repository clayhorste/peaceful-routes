namespace PeacefulRoutes.Core.Services;

public interface IGeocodingService
{
    Task<IReadOnlyList<Models.GeocodeResult>> SearchAsync(string query, int limit = 5, CancellationToken cancellationToken = default);
}
