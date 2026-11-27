using GraphDev.Domain.Common;

namespace GraphDev.Domain.Entities;

public class ServiceEndpoint : BaseEntity
{
    public Guid EndpointId { get; set; } = Guid.NewGuid();
    public Guid ServiceId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = "GET";
    public string? SchemaDefinition { get; set; }

    // Navigation properties
    public MicroserviceNode Service { get; set; } = null!;
    public ICollection<DependencyEdge> DependentEdges { get; set; } = new List<DependencyEdge>();
}
