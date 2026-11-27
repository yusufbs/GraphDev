using FluentValidation;
using GraphDev.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GraphDev.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<ITopologyService, TopologyService>();

        return services;
    }
}
