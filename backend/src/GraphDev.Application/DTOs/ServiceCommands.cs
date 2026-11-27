using GraphDev.Domain.Enums;

namespace GraphDev.Application.DTOs;

public record CreateEndpointRequest(
    string Path,
    string HttpMethod,
    string? SchemaDefinition
);

public record CreateServiceRequest(
    Guid? ServiceId,
    string Name,
    string Description,
    string OwnerTeam,
    string LanguageOrFramework,
    EnvironmentType Environment,
    List<CreateEndpointRequest>? Endpoints
);

public record CreateDependencyRequest(
    Guid SourceServiceId,
    Guid TargetServiceId,
    Guid? SourceEndpointId,
    CommunicationType CommunicationType,
    DependencyStatus Status
);

public record ImpactedServiceNode(
    Guid ServiceId,
    string Name,
    string OwnerTeam,
    EnvironmentType Environment,
    int DepthFromSource,
    string ViaCommunicationType,
    Guid DependencyId
);

public record DownstreamImpactDto(
    Guid RootServiceId,
    string RootServiceName,
    int TotalImpactedServices,
    IReadOnlyList<ImpactedServiceNode> ImpactedServices
);
