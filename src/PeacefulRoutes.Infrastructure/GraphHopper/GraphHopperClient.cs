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
        CancellationToken cancellationToken = default);
}

public sealed class GraphHopperClient : IGraphHopperClient
{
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
        CancellationToken cancellationToken = default)
    {
        var points = new List<string> { FormatPoint(origin) };
        if (viaPoints is not null)
        {
            points.AddRange(viaPoints.Select(FormatPoint));
        }

        points.Add(FormatPoint(destination));

        var query = new List<string>
        {
            $"point={Uri.EscapeDataString(points[0])}"
        };

        for (var i = 1; i < points.Count; i++)
        {
            query.Add($"point={Uri.EscapeDataString(points[i])}");
        }

        query.Add("points_encoded=false");
        query.Add("instructions=true");
        query.Add("calc_points=true");
        query.Add("details=road_class");
        query.Add("details=street_name");
        query.Add($"profile={RouteProfileRegistry.GetGraphHopperProfile(profile)}");
        query.Add("ch.disable=true");

        if (profile != RouteProfileId.Fastest)
        {
            var customModel = RouteProfileRegistry.GetCustomModel(profile).RootElement.GetRawText();
            query.Add($"custom_model={Uri.EscapeDataString(customModel)}");
        }

        var url = $"route?{string.Join("&", query)}";
        _logger.LogDebug("GraphHopper request: {Url}", url);

        using var response = await _httpClient.GetAsync(url, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("GraphHopper error {Status}: {Body}", response.StatusCode, body);
            throw new InvalidOperationException($"GraphHopper routing failed: {response.StatusCode}");
        }

        var routeResponse = JsonSerializer.Deserialize<GraphHopperRouteResponse>(body)
            ?? throw new InvalidOperationException("Invalid GraphHopper response.");

        var path = routeResponse.Paths?.FirstOrDefault()
            ?? throw new InvalidOperationException("GraphHopper returned no route.");

        return path;
    }

    private static string FormatPoint(LatLng point) => $"{point.Latitude},{point.Longitude}";
}
