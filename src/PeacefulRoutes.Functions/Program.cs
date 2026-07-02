using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PeacefulRoutes.Functions.GraphQL;
using PeacefulRoutes.Infrastructure;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services
    .AddGraphQLFunction()
    .AddQueryType<Query>();

builder.Services.AddPeacefulRoutesInfrastructure(builder.Configuration);

builder.Build().Run();
