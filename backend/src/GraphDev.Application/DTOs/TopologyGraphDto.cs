using GraphDev.Domain.Enums;

namespace GraphDev.Application.DTOs;

public record EndpointDto(
    Guid EndpointId,
    Guid ServiceId,
    string Path,
    string HttpMethod,
    string? SchemaDefinition,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record ServiceDto(
    Guid ServiceId,
    string Name,
    string Description,
    string OwnerTeam,
    string LanguageOrFramework,
    EnvironmentType Environment,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<EndpointDto> Endpoints
);

public record DependencyDto(
    Guid DependencyId,
    Guid SourceServiceId,
    string SourceServiceName,
    Guid TargetServiceId,
    string TargetServiceName,
    Guid? SourceEndpointId,
    CommunicationType CommunicationType,
    DependencyStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record TopologyGraphDto(
    IReadOnlyList<ServiceDto> Nodes,
    IReadOnlyList<DependencyDto> Edges
);
