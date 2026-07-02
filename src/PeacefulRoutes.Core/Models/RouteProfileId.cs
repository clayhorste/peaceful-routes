using HotChocolate;

namespace PeacefulRoutes.Core.Models;

public enum RouteProfileId
{
    [GraphQLName("PEACEFUL")]
    Peaceful,

    [GraphQLName("BALANCED")]
    Balanced,

    [GraphQLName("FASTEST")]
    Fastest
}
