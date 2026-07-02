using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Core.Options;
using PeacefulRoutes.Core.Services;

namespace PeacefulRoutes.Infrastructure.Nominatim;

public sealed class NominatimGeocodingService : IGeocodingService
{
    private readonly HttpClient _httpClient;
    private readonly NominatimOptions _options;
    private readonly ILogger<NominatimGeocodingService> _logger;

    public NominatimGeocodingService(
        HttpClient httpClient,
        IOptions<NominatimOptions> options,
        ILogger<NominatimGeocodingService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        if (_httpClient.BaseAddress is null && !string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            _httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
        }

        if (!_httpClient.DefaultRequestHeaders.Contains("User-Agent"))
        {
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", _options.UserAgent);
        }
    }

    public async Task<IReadOnlyList<GeocodeResult>> SearchAsync(
        string query,
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var url =
            $"search?q={Uri.EscapeDataString(query)}&format=json&limit={limit}&addressdetails=1&countrycodes={Uri.EscapeDataString(_options.CountryCodes)}";

        try
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Nominatim error {Status}: {Body}", response.StatusCode, body);
                return [];
            }

            var results = JsonSerializer.Deserialize<List<NominatimResult>>(body);
            if (results is null || results.Count == 0)
            {
                return [];
            }

            return results
                .Select(r =>
                {
                    if (!TryParseCoordinate(r.Latitude, out var lat) || !TryParseCoordinate(r.Longitude, out var lon))
                    {
                        return null;
                    }

                    return new GeocodeResult(
                        r.DisplayName ?? query,
                        new LatLng(lat, lon),
                        r.Address?.City ?? r.Address?.Town ?? r.Address?.Village,
                        r.Address?.State);
                })
                .Where(r => r is not null)
                .Cast<GeocodeResult>()
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Nominatim request failed for query {Query}", query);
            return [];
        }
    }

    private static bool TryParseCoordinate(string? value, out double coordinate)
    {
        coordinate = 0;
        return !string.IsNullOrWhiteSpace(value)
            && double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out coordinate);
    }

    private sealed class NominatimResult
    {
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }

        [JsonPropertyName("lat")]
        public string? Latitude { get; set; }

        [JsonPropertyName("lon")]
        public string? Longitude { get; set; }

        [JsonPropertyName("address")]
        public NominatimAddress? Address { get; set; }
    }

    private sealed class NominatimAddress
    {
        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("town")]
        public string? Town { get; set; }

        [JsonPropertyName("village")]
        public string? Village { get; set; }

        [JsonPropertyName("state")]
        public string? State { get; set; }
    }
}
