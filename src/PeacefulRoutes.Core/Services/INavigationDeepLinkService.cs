namespace PeacefulRoutes.Core.Services;

public interface INavigationDeepLinkService
{
    Models.NavigationDeepLinks BuildLinks(
        Models.LatLng origin,
        Models.LatLng destination,
        IReadOnlyList<Models.LatLng> viaPoints);
}
