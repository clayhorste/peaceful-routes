using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PeacefulRoutes.Core.Models;
using PeacefulRoutes.Core.Options;
using PeacefulRoutes.Core.Profiles;

namespace PeacefulRoutes.Infrastructure.GraphHopper;

public interface IGraphHopperClient
{
    Task<GraphHopperPath> RouteAsync(
        LatLng origin,
        LatLng destination,
        RouteProfileId profile,
        IReadOnlyList<LatLng>? viaPoints = null,
        RouteWeighting? weighting = null,
        CancellationToken cancellationToken = default);
}

public sealed class GraphHopperClient : IGraphHopperClient
{
    private const string VehicleProfile = "car";

    private readonly HttpClient _httpClient;
    private readonly ILogger<GraphHopperClient> _logger;

    public GraphHopperClient(HttpClient httpClient, IOptions<GraphHopperOptions> options, ILogger<GraphHopperClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        if (_httpClient.BaseAddress is null)
        {
            _httpClient.BaseAddress = new Uri(options.Value.BaseUrl.TrimEnd('/') + "/");
        }
    }

    public async Task<GraphHopperPath> RouteAsync(
        LatLng origin,
        LatLng destination,
        RouteProfileId profile,
        IReadOnlyList<LatLng>? viaPoints = null,
        RouteWeighting? weighting = null,
        CancellationToken cancellationToken = default)
    {
        var points = new List<double[]> { new[] { origin.Longitude, origin.Latitude } };
        if (viaPoints is not null)
        {
            points.AddRange(viaPoints.Select(p => new[] { p.Longitude, p.Latitude }));
        }

        points.Add(new[] { destination.Longitude, destination.Latitude });

        var request = new GraphHopperRouteRequest
        {
            Points = points,
            Profile = VehicleProfile,
            PointsEncoded = false,
            Instructions = true,
            CalcPoints = true,
            ChDisable = true
        };

        if (profile != RouteProfileId.Fastest)
        {
            var resolvedWeighting = CustomModelBuilder.Resolve(profile, weighting);
            request.CustomModel = CustomModelBuilder.Build(resolvedWeighting).RootElement.Clone();
        }

        _logger.LogDebug(
            "GraphHopper POST /route profile={Profile} customModel={HasCustomModel}",
            profile,
            request.CustomModel.HasValue);

        using var response = await _httpClient.PostAsJsonAsync("route", request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("GraphHopper error {Status}: {Body}", response.StatusCode, body);
            throw CreateRoutingException(body, response.StatusCode);
        }

        var routeResponse = JsonSerializer.Deserialize<GraphHopperRouteResponse>(body)
            ?? throw new InvalidOperationException("Invalid GraphHopper response.");

        var path = routeResponse.Paths?.FirstOrDefault()
            ?? throw new InvalidOperationException("GraphHopper returned no route.");

        return path;
    }

    private static GraphHopperRoutingException CreateRoutingException(string body, System.Net.HttpStatusCode status)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var message = doc.RootElement.TryGetProperty("message", out var messageElement)
                ? messageElement.GetString()
                : null;

            if (message is not null &&
                message.Contains("out of bounds", StringComparison.OrdinalIgnoreCase))
            {
                return new GraphHopperRoutingException(
                    "Your origin or destination is outside the map loaded in local GraphHopper. " +
                    "Photon can search the whole USA, but routing only works inside the OSM extract in docker/data/region.osm.pbf. " +
                    "Cross-state trips need a combined extract (e.g. ./scripts/download-osm-region.sh georgia-florida). " +
                    "Then restart GraphHopper and try again.",
                    isOutOfBounds: true);
            }

            if (message is not null)
            {
                return new GraphHopperRoutingException($"GraphHopper routing failed ({status}): {message}");
            }
        }
        catch (JsonException)
        {
        }

        return new GraphHopperRoutingException($"GraphHopper routing failed: {status}");
    }
}
