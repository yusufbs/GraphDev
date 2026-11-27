using GraphDev.Application.DTOs;

namespace GraphDev.Application.Services;

public interface ITopologyService
{
    Task<TopologyGraphDto> GetTopologyGraphAsync(CancellationToken cancellationToken = default);
    Task<ServiceDto> RegisterOrUpdateServiceAsync(CreateServiceRequest request, CancellationToken cancellationToken = default);
    Task<DependencyDto> ConnectDependencyAsync(CreateDependencyRequest request, CancellationToken cancellationToken = default);
    Task<DownstreamImpactDto> AnalyzeDownstreamImpactAsync(Guid serviceId, CancellationToken cancellationToken = default);
}
