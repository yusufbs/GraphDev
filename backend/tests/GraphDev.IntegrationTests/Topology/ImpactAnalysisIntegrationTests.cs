using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using GraphDev.Application.DTOs;
using GraphDev.Domain.Enums;
using GraphDev.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace GraphDev.IntegrationTests.Topology;

public class ImpactAnalysisIntegrationTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task GetImpactAnalysis_WalksDownstreamChainRecursivelyAndHandlesCycles()
    {
        // Arrange: Create a 4-tier architecture chain:
        // CoreAuthDB (Target of AuthService)
        // AuthService (Target of OrderService)
        // OrderService (Target of ApiGateway)
        // Cyclic: AuthService also calls OrderService (cycle)

        var authDbId = Guid.NewGuid();
        var authServiceId = Guid.NewGuid();
        var orderServiceId = Guid.NewGuid();
        var apiGatewayId = Guid.NewGuid();

        // 1. Create Services
        var servicesToCreate = new[]
        {
            new CreateServiceRequest(authDbId, "CoreAuthDB", "Authentication DB Cluster", "InfraTeam", "PostgreSQL", EnvironmentType.Prod, null),
            new CreateServiceRequest(authServiceId, "AuthService", "JWT & Identity Provider", "SecurityTeam", "Go", EnvironmentType.Prod, null),
            new CreateServiceRequest(orderServiceId, "OrderService", "Order Processing & Checkout", "CheckoutTeam", ".NET 10", EnvironmentType.Prod, null),
            new CreateServiceRequest(apiGatewayId, "ApiGateway", "Public Edge Ingress", "PlatformTeam", "Envoy/Rust", EnvironmentType.Prod, null)
        };

        foreach (var svc in servicesToCreate)
        {
            var res = await _client.PostAsJsonAsync("/api/v1/services", svc);
            res.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // 2. Connect dependencies:
        // AuthService calls CoreAuthDB (AuthService is Source, CoreAuthDB is Target)
        // OrderService calls AuthService (OrderService is Source, AuthService is Target)
        // ApiGateway calls OrderService (ApiGateway is Source, OrderService is Target)
        // Cycle: AuthService calls OrderService as well (AuthService -> OrderService)
        var dependencies = new[]
        {
            new CreateDependencyRequest(authServiceId, authDbId, null, CommunicationType.REST, DependencyStatus.Active),
            new CreateDependencyRequest(orderServiceId, authServiceId, null, CommunicationType.gRPC, DependencyStatus.Active),
            new CreateDependencyRequest(apiGatewayId, orderServiceId, null, CommunicationType.REST, DependencyStatus.Active),
            new CreateDependencyRequest(authServiceId, orderServiceId, null, CommunicationType.Kafka, DependencyStatus.Active) // cycle
        };

        foreach (var dep in dependencies)
        {
            var res = await _client.PostAsJsonAsync("/api/v1/dependencies", dep);
            res.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // Act: Query impact analysis for CoreAuthDB if it fails
        var response = await _client.GetAsync($"/api/v1/services/{authDbId}/impact-analysis");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        var impact = JsonSerializer.Deserialize<DownstreamImpactDto>(content, JsonOptions);

        impact.Should().NotBeNull();
        impact!.RootServiceId.Should().Be(authDbId);
        impact.RootServiceName.Should().Be("CoreAuthDB");

        // CoreAuthDB failure affects:
        // AuthService directly (depth 1)
        // OrderService directly calling AuthService (depth 2)
        // ApiGateway calling OrderService (depth 3)
        // Cycle is handled without hanging or duplicate entries
        impact.TotalImpactedServices.Should().Be(3);
        impact.ImpactedServices.Select(s => s.Name).Should().Contain(["AuthService", "OrderService", "ApiGateway"]);

        var authNode = impact.ImpactedServices.First(s => s.Name == "AuthService");
        authNode.DepthFromSource.Should().Be(1);

        var orderNode = impact.ImpactedServices.First(s => s.Name == "OrderService");
        orderNode.DepthFromSource.Should().Be(2);

        var gatewayNode = impact.ImpactedServices.First(s => s.Name == "ApiGateway");
        gatewayNode.DepthFromSource.Should().Be(3);
    }

    [Fact]
    public async Task GetImpactAnalysis_WhenNonExistentService_Returns404ProblemDetails()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/v1/services/{nonExistentId}/impact-analysis");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var content = await response.Content.ReadAsStringAsync();
        var problem = JsonSerializer.Deserialize<ProblemDetails>(content, JsonOptions);

        problem.Should().NotBeNull();
        problem!.Status.Should().Be(404);
        problem.Title.Should().Be("Resource Not Found");
        problem.Detail.Should().Contain(nonExistentId.ToString());
    }

    [Fact]
    public async Task RegisterService_WithInvalidPayload_Returns400ProblemDetails()
    {
        // Arrange: Missing required fields
        var invalidPayload = new CreateServiceRequest(
            null,
            "", // invalid empty name
            "desc",
            "", // invalid empty team
            "", // invalid empty language
            EnvironmentType.Dev,
            null
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/services", invalidPayload);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var content = await response.Content.ReadAsStringAsync();
        var problem = JsonSerializer.Deserialize<ProblemDetails>(content, JsonOptions);

        problem.Should().NotBeNull();
        problem!.Status.Should().Be(400);
        problem.Title.Should().Be("Validation Failed");
        problem.Extensions.Should().ContainKey("errors");
    }
}
