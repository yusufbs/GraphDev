using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using GraphDev.Application.DTOs;
using GraphDev.Domain.Enums;
using GraphDev.IntegrationTests.Infrastructure;
using Xunit;

namespace GraphDev.IntegrationTests.Topology;

public class TopologyEndpointTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task GetTopology_ReturnsGraphWithRegisteredNodesAndEdges()
    {
        // Arrange: Register two services with endpoints and connect them
        var service1Id = Guid.NewGuid();
        var service2Id = Guid.NewGuid();

        var service1 = new CreateServiceRequest(
            service1Id,
            $"CatalogSvc_{Guid.NewGuid():N}",
            "Product catalog service",
            "CatalogSquad",
            "C# / ASP.NET",
            EnvironmentType.Staging,
            new List<CreateEndpointRequest>
            {
                new("/api/v1/products", "GET", "{\"type\":\"array\"}"),
                new("/api/v1/products", "POST", "{\"type\":\"object\"}")
            }
        );

        var service2 = new CreateServiceRequest(
            service2Id,
            $"SearchSvc_{Guid.NewGuid():N}",
            "Search and indexing service",
            "SearchSquad",
            "Python / FastAPI",
            EnvironmentType.Staging,
            null
        );

        await _client.PostAsJsonAsync("/api/v1/services", service1);
        await _client.PostAsJsonAsync("/api/v1/services", service2);

        var dependency = new CreateDependencyRequest(
            service2Id,
            service1Id,
            null,
            CommunicationType.REST,
            DependencyStatus.Active
        );

        await _client.PostAsJsonAsync("/api/v1/dependencies", dependency);

        // Act
        var response = await _client.GetAsync("/api/v1/topology");

        // Assert
        var content = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, because: content);
        var graph = JsonSerializer.Deserialize<TopologyGraphDto>(content, JsonOptions);

        graph.Should().NotBeNull();
        graph!.Nodes.Should().Contain(n => n.ServiceId == service1Id);
        graph.Nodes.Should().Contain(n => n.ServiceId == service2Id);

        var catalogNode = graph.Nodes.First(n => n.ServiceId == service1Id);
        catalogNode.Endpoints.Should().HaveCount(2);

        graph.Edges.Should().Contain(e => e.SourceServiceId == service2Id && e.TargetServiceId == service1Id);
    }
}
