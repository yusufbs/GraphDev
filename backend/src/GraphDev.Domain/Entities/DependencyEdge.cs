using GraphDev.Domain.Common;
using GraphDev.Domain.Enums;

namespace GraphDev.Domain.Entities;

public class DependencyEdge : BaseEntity
{
    public Guid DependencyId { get; set; } = Guid.NewGuid();
    public Guid SourceServiceId { get; set; }
    public Guid TargetServiceId { get; set; }
    public Guid? SourceEndpointId { get; set; }
    public CommunicationType CommunicationType { get; set; } = CommunicationType.REST;
    public DependencyStatus Status { get; set; } = DependencyStatus.Active;

    // Navigation properties
    public MicroserviceNode SourceService { get; set; } = null!;
    public MicroserviceNode TargetService { get; set; } = null!;
    public ServiceEndpoint? SourceEndpoint { get; set; }
}
