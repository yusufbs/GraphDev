using GraphDev.Application.Common.Interfaces;
using GraphDev.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GraphDev.Infrastructure.Persistence;

public class GraphDevDbContext(DbContextOptions<GraphDevDbContext> options) : DbContext(options), IGraphDevDbContext
{
    public DbSet<MicroserviceNode> Services => Set<MicroserviceNode>();
    public DbSet<ServiceEndpoint> Endpoints => Set<ServiceEndpoint>();
    public DbSet<DependencyEdge> Dependencies => Set<DependencyEdge>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GraphDevDbContext).Assembly);
    }
}
