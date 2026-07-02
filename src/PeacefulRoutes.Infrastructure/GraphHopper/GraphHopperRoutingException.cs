namespace PeacefulRoutes.Infrastructure.GraphHopper;

public sealed class GraphHopperRoutingException : Exception
{
    public GraphHopperRoutingException(string message, bool isOutOfBounds = false, Exception? innerException = null)
        : base(message, innerException)
    {
        IsOutOfBounds = isOutOfBounds;
    }

    public bool IsOutOfBounds { get; }
}
