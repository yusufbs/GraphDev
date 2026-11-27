using GraphDev.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GraphDev.Application.Common.Interfaces;

public interface IGraphDevDbContext
{
    DbSet<MicroserviceNode> Services { get; }
    DbSet<ServiceEndpoint> Endpoints { get; }
    DbSet<DependencyEdge> Dependencies { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
