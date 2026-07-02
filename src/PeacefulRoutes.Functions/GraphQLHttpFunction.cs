using HotChocolate.AzureFunctions;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace PeacefulRoutes.Functions;

public sealed class GraphQLHttpFunction
{
    private readonly IGraphQLRequestExecutor _executor;
    private readonly ILogger<GraphQLHttpFunction> _logger;

    public GraphQLHttpFunction(IGraphQLRequestExecutor executor, ILogger<GraphQLHttpFunction> logger)
    {
        _executor = executor;
        _logger = logger;
    }

    [Function("GraphQLHttpFunction")]
    public Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = "graphql/{**slug}")] HttpRequestData request)
    {
        _logger.LogDebug("GraphQL request: {Method} {Url}", request.Method, request.Url);
        return _executor.ExecuteAsync(request);
    }
}
