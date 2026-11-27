using GraphDev.Domain.Common;
using GraphDev.Domain.Enums;

namespace GraphDev.Domain.Entities;

public class MicroserviceNode : BaseEntity
{
    public Guid ServiceId { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OwnerTeam { get; set; } = string.Empty;
    public string LanguageOrFramework { get; set; } = string.Empty;
    public EnvironmentType Environment { get; set; } = EnvironmentType.Dev;

    // Navigation properties
    public ICollection<ServiceEndpoint> Endpoints { get; set; } = new List<ServiceEndpoint>();
    public ICollection<DependencyEdge> OutgoingDependencies { get; set; } = new List<DependencyEdge>();
    public ICollection<DependencyEdge> IncomingDependencies { get; set; } = new List<DependencyEdge>();
}
