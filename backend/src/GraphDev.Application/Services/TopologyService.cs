using GraphDev.Application.Common.Exceptions;
using GraphDev.Application.Common.Interfaces;
using GraphDev.Application.DTOs;
using GraphDev.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GraphDev.Application.Services;

public class TopologyService(IGraphDevDbContext dbContext) : ITopologyService
{
    public async Task<TopologyGraphDto> GetTopologyGraphAsync(CancellationToken cancellationToken = default)
    {
        var services = await dbContext.Services
            .AsNoTracking()
            .Include(s => s.Endpoints)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);

        var dependencies = await dbContext.Dependencies
            .AsNoTracking()
            .Include(d => d.SourceService)
            .Include(d => d.TargetService)
            .OrderBy(d => d.SourceService.Name)
            .ToListAsync(cancellationToken);

        var nodeDtos = services.Select(s => new ServiceDto(
            s.ServiceId,
            s.Name,
            s.Description,
            s.OwnerTeam,
            s.LanguageOrFramework,
            s.Environment,
            s.CreatedAt,
            s.UpdatedAt,
            s.Endpoints.Select(e => new EndpointDto(
                e.EndpointId,
                e.ServiceId,
                e.Path,
                e.HttpMethod,
                e.SchemaDefinition,
                e.CreatedAt,
                e.UpdatedAt
            )).ToList()
        )).ToList();

        var edgeDtos = dependencies.Select(d => new DependencyDto(
            d.DependencyId,
            d.SourceServiceId,
            d.SourceService?.Name ?? "Unknown",
            d.TargetServiceId,
            d.TargetService?.Name ?? "Unknown",
            d.SourceEndpointId,
            d.CommunicationType,
            d.Status,
            d.CreatedAt,
            d.UpdatedAt
        )).ToList();

        return new TopologyGraphDto(nodeDtos, edgeDtos);
    }

    public async Task<ServiceDto> RegisterOrUpdateServiceAsync(CreateServiceRequest request, CancellationToken cancellationToken = default)
    {
        MicroserviceNode? entity = null;

        if (request.ServiceId.HasValue && request.ServiceId.Value != Guid.Empty)
        {
            entity = await dbContext.Services
                .Include(s => s.Endpoints)
                .FirstOrDefaultAsync(s => s.ServiceId == request.ServiceId.Value, cancellationToken);
        }
        else
        {
            entity = await dbContext.Services
                .Include(s => s.Endpoints)
                .FirstOrDefaultAsync(s => s.Name.ToLower() == request.Name.ToLower(), cancellationToken);
        }

        var isNew = entity == null;
        if (isNew)
        {
            entity = new MicroserviceNode
            {
                ServiceId = request.ServiceId ?? Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            };
            await dbContext.Services.AddAsync(entity, cancellationToken);
        }

        entity!.Name = request.Name.Trim();
        entity.Description = request.Description.Trim();
        entity.OwnerTeam = request.OwnerTeam.Trim();
        entity.LanguageOrFramework = request.LanguageOrFramework.Trim();
        entity.Environment = request.Environment;
        entity.UpdatedAt = DateTime.UtcNow;

        if (request.Endpoints != null)
        {
            // Retain existing endpoints or merge/add new ones
            var existingMap = entity.Endpoints.ToDictionary(e => $"{e.HttpMethod.ToUpperInvariant()}:{e.Path.ToLowerInvariant()}");

            foreach (var ep in request.Endpoints)
            {
                var key = $"{ep.HttpMethod.ToUpperInvariant()}:{ep.Path.ToLowerInvariant()}";
                if (existingMap.TryGetValue(key, out var existing))
                {
                    existing.SchemaDefinition = ep.SchemaDefinition;
                    existing.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    entity.Endpoints.Add(new ServiceEndpoint
                    {
                        EndpointId = Guid.NewGuid(),
                        ServiceId = entity.ServiceId,
                        HttpMethod = ep.HttpMethod.ToUpperInvariant(),
                        Path = ep.Path,
                        SchemaDefinition = ep.SchemaDefinition,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new ServiceDto(
            entity.ServiceId,
            entity.Name,
            entity.Description,
            entity.OwnerTeam,
            entity.LanguageOrFramework,
            entity.Environment,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.Endpoints.Select(e => new EndpointDto(
                e.EndpointId,
                e.ServiceId,
                e.Path,
                e.HttpMethod,
                e.SchemaDefinition,
                e.CreatedAt,
                e.UpdatedAt
            )).ToList()
        );
    }

    public async Task<DependencyDto> ConnectDependencyAsync(CreateDependencyRequest request, CancellationToken cancellationToken = default)
    {
        var sourceExists = await dbContext.Services.AnyAsync(s => s.ServiceId == request.SourceServiceId, cancellationToken);
        if (!sourceExists)
            throw new NotFoundException(nameof(MicroserviceNode), request.SourceServiceId);

        var targetExists = await dbContext.Services.AnyAsync(s => s.ServiceId == request.TargetServiceId, cancellationToken);
        if (!targetExists)
            throw new NotFoundException(nameof(MicroserviceNode), request.TargetServiceId);

        if (request.SourceEndpointId.HasValue)
        {
            var endpointExists = await dbContext.Endpoints.AnyAsync(
                e => e.EndpointId == request.SourceEndpointId.Value && e.ServiceId == request.SourceServiceId,
                cancellationToken);
            if (!endpointExists)
                throw new NotFoundException(nameof(ServiceEndpoint), request.SourceEndpointId.Value);
        }

        // Check if identical dependency exists
        var existing = await dbContext.Dependencies
            .Include(d => d.SourceService)
            .Include(d => d.TargetService)
            .FirstOrDefaultAsync(d =>
                d.SourceServiceId == request.SourceServiceId &&
                d.TargetServiceId == request.TargetServiceId &&
                d.SourceEndpointId == request.SourceEndpointId,
                cancellationToken);

        if (existing != null)
        {
            existing.CommunicationType = request.CommunicationType;
            existing.Status = request.Status;
            existing.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);

            return new DependencyDto(
                existing.DependencyId,
                existing.SourceServiceId,
                existing.SourceService?.Name ?? "Unknown",
                existing.TargetServiceId,
                existing.TargetService?.Name ?? "Unknown",
                existing.SourceEndpointId,
                existing.CommunicationType,
                existing.Status,
                existing.CreatedAt,
                existing.UpdatedAt
            );
        }

        var dependency = new DependencyEdge
        {
            DependencyId = Guid.NewGuid(),
            SourceServiceId = request.SourceServiceId,
            TargetServiceId = request.TargetServiceId,
            SourceEndpointId = request.SourceEndpointId,
            CommunicationType = request.CommunicationType,
            Status = request.Status,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await dbContext.Dependencies.AddAsync(dependency, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var source = await dbContext.Services.FindAsync([request.SourceServiceId], cancellationToken);
        var target = await dbContext.Services.FindAsync([request.TargetServiceId], cancellationToken);

        return new DependencyDto(
            dependency.DependencyId,
            dependency.SourceServiceId,
            source?.Name ?? "Unknown",
            dependency.TargetServiceId,
            target?.Name ?? "Unknown",
            dependency.SourceEndpointId,
            dependency.CommunicationType,
            dependency.Status,
            dependency.CreatedAt,
            dependency.UpdatedAt
        );
    }

    public async Task<DownstreamImpactDto> AnalyzeDownstreamImpactAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var rootService = await dbContext.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ServiceId == serviceId, cancellationToken);

        if (rootService == null)
            throw new NotFoundException(nameof(MicroserviceNode), serviceId);

        // Fetch all dependencies and services to perform topological downstream search in memory
        var allDependencies = await dbContext.Dependencies
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var allServices = await dbContext.Services
            .AsNoTracking()
            .ToDictionaryAsync(s => s.ServiceId, cancellationToken);

        // Map: TargetServiceId -> list of edges where TargetService is consumed by SourceService
        // If TargetService fails, all SourceServices calling it are directly downstream impacted.
        var callersMap = allDependencies
            .GroupBy(d => d.TargetServiceId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var impactedNodes = new List<ImpactedServiceNode>();
        var visited = new HashSet<Guid> { serviceId };
        var queue = new Queue<(Guid ServiceId, int Depth)>();

        queue.Enqueue((serviceId, 0));

        while (queue.Count > 0)
        {
            var (currentServiceId, currentDepth) = queue.Dequeue();

            if (callersMap.TryGetValue(currentServiceId, out var incomingCallers))
            {
                foreach (var edge in incomingCallers)
                {
                    var callerId = edge.SourceServiceId;
                    if (!visited.Contains(callerId))
                    {
                        visited.Add(callerId);
                        if (allServices.TryGetValue(callerId, out var callerService))
                        {
                            impactedNodes.Add(new ImpactedServiceNode(
                                callerService.ServiceId,
                                callerService.Name,
                                callerService.OwnerTeam,
                                callerService.Environment,
                                currentDepth + 1,
                                edge.CommunicationType.ToString(),
                                edge.DependencyId
                            ));
                            queue.Enqueue((callerId, currentDepth + 1));
                        }
                    }
                }
            }
        }

        return new DownstreamImpactDto(
            rootService.ServiceId,
            rootService.Name,
            impactedNodes.Count,
            impactedNodes.OrderBy(n => n.DepthFromSource).ThenBy(n => n.Name).ToList()
        );
    }
}
