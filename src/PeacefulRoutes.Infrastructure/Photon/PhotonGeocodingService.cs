using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Core.Options;
using PeacefulRoutes.Core.Services;

namespace PeacefulRoutes.Infrastructure.Photon;

public sealed class PhotonGeocodingService : IGeocodingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PhotonGeocodingService> _logger;

    public PhotonGeocodingService(HttpClient httpClient, IOptions<PhotonOptions> options, ILogger<PhotonGeocodingService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        if (_httpClient.BaseAddress is null && !string.IsNullOrWhiteSpace(options.Value.BaseUrl))
        {
            _httpClient.BaseAddress = new Uri(options.Value.BaseUrl.TrimEnd('/') + "/");
        }
    }

    public async Task<IReadOnlyList<GeocodeResult>> SearchAsync(string query, int limit = 5, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        if (_httpClient.BaseAddress is null)
        {
            _logger.LogWarning("Photon BaseUrl is not configured");
            return [];
        }

        var url = $"api?q={Uri.EscapeDataString(query)}&limit={limit}&lang=en";
        try
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Photon error {Status}: {Body}", response.StatusCode, body);
                return [];
            }

            var photonResponse = JsonSerializer.Deserialize<PhotonResponse>(body);
            if (photonResponse?.Features is null)
            {
                return [];
            }

            return photonResponse.Features
                .Where(f => f.Geometry?.Coordinates is { Count: >= 2 })
                .Select(f =>
                {
                    var coords = f.Geometry!.Coordinates!;
                    var props = f.Properties ?? new PhotonProperties();
                    var label = BuildLabel(props);
                    return new GeocodeResult(
                        label,
                        new LatLng(coords[1], coords[0]),
                        props.City,
                        props.State);
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Photon request failed for query {Query}", query);
            return [];
        }
    }

    private static string BuildLabel(PhotonProperties props)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(props.HouseNumber)) parts.Add(props.HouseNumber);
        if (!string.IsNullOrWhiteSpace(props.Street)) parts.Add(props.Street);
        if (!string.IsNullOrWhiteSpace(props.Name) && !parts.Contains(props.Name)) parts.Add(props.Name);
        if (!string.IsNullOrWhiteSpace(props.City)) parts.Add(props.City);
        if (!string.IsNullOrWhiteSpace(props.State)) parts.Add(props.State);
        if (!string.IsNullOrWhiteSpace(props.Country)) parts.Add(props.Country);
        return parts.Count > 0 ? string.Join(", ", parts.Distinct()) : "Unknown location";
    }
}
