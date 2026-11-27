using GraphDev.Application.Common.Interfaces;
using GraphDev.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GraphDev.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration,
        string? environmentName = null)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var isTest = string.Equals(environmentName, "Testing", StringComparison.OrdinalIgnoreCase);

        if (isTest ||
            string.IsNullOrWhiteSpace(connectionString) ||
            connectionString.Contains("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<GraphDevDbContext>(options =>
                options.UseInMemoryDatabase("GraphDevDb"));
        }
        else
        {
            services.AddDbContext<GraphDevDbContext>(options =>
                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(GraphDevDbContext).Assembly.FullName);
                    sqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
                }));
        }

        services.AddScoped<IGraphDevDbContext>(provider => provider.GetRequiredService<GraphDevDbContext>());

        return services;
    }
}
