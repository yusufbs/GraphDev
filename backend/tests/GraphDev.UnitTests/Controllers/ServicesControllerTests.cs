using FluentValidation;
using FluentValidation.Results;
using FluentAssertions;
using GraphDev.Api.Controllers;
using AppValidationException = GraphDev.Application.Common.Exceptions.ValidationException;
using GraphDev.Application.Common.Exceptions;
using GraphDev.Application.DTOs;
using GraphDev.Application.Services;
using GraphDev.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GraphDev.UnitTests.Controllers;

public class ServicesControllerTests
{
    private readonly Mock<ITopologyService> _topologyServiceMock;
    private readonly Mock<IValidator<CreateServiceRequest>> _validatorMock;
    private readonly ServicesController _controller;

    public ServicesControllerTests()
    {
        _topologyServiceMock = new Mock<ITopologyService>();
        _validatorMock = new Mock<IValidator<CreateServiceRequest>>();
        _controller = new ServicesController(_topologyServiceMock.Object, _validatorMock.Object);
    }

    [Fact]
    public async Task RegisterOrUpdateService_WithValidRequest_ReturnsOkWithServiceDto()
    {
        // Arrange
        var request = new CreateServiceRequest(
            null,
            "OrdersService",
            "Processes orders",
            "CheckoutTeam",
            ".NET 10",
            EnvironmentType.Prod,
            null
        );

        _validatorMock
            .Setup(v => v.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        var expectedDto = new ServiceDto(
            Guid.NewGuid(),
            request.Name,
            request.Description,
            request.OwnerTeam,
            request.LanguageOrFramework,
            request.Environment,
            DateTime.UtcNow,
            DateTime.UtcNow,
            new List<EndpointDto>()
        );

        _topologyServiceMock
            .Setup(s => s.RegisterOrUpdateServiceAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        // Act
        var actionResult = await _controller.RegisterOrUpdateService(request, CancellationToken.None);

        // Assert
        actionResult.Result.Should().BeOfType<OkObjectResult>();
        var okResult = actionResult.Result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(expectedDto);
    }

    [Fact]
    public async Task RegisterOrUpdateService_WithInvalidRequest_ThrowsValidationException()
    {
        // Arrange
        var request = new CreateServiceRequest(
            null,
            "", // Invalid: empty name
            "Desc",
            "Team",
            "C#",
            EnvironmentType.Dev,
            null
        );

        var failures = new List<ValidationFailure>
        {
            new("Name", "Service name is required.")
        };

        _validatorMock
            .Setup(v => v.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(failures));

        // Act & Assert
        Func<Task> act = async () => await _controller.RegisterOrUpdateService(request, CancellationToken.None);

        await act.Should().ThrowAsync<AppValidationException>()
            .Where(e => e.Errors.ContainsKey("Name"));
    }

    [Fact]
    public async Task GetImpactAnalysis_WhenServiceNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();
        _topologyServiceMock
            .Setup(s => s.AnalyzeDownstreamImpactAsync(nonExistentId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("MicroserviceNode", nonExistentId));

        // Act & Assert
        Func<Task> act = async () => await _controller.GetImpactAnalysis(nonExistentId, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"*{nonExistentId}*");
    }

    [Fact]
    public async Task GetImpactAnalysis_WhenServiceExists_ReturnsOkWithImpactAnalysis()
    {
        // Arrange
        var serviceId = Guid.NewGuid();
        var impactDto = new DownstreamImpactDto(
            serviceId,
            "PaymentGateway",
            2,
            new List<ImpactedServiceNode>
            {
                new(Guid.NewGuid(), "OrderService", "SalesTeam", EnvironmentType.Prod, 1, "REST", Guid.NewGuid()),
                new(Guid.NewGuid(), "NotificationService", "CommsTeam", EnvironmentType.Prod, 2, "Kafka", Guid.NewGuid())
            }
        );

        _topologyServiceMock
            .Setup(s => s.AnalyzeDownstreamImpactAsync(serviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(impactDto);

        // Act
        var result = await _controller.GetImpactAnalysis(serviceId, CancellationToken.None);

        // Assert
        result.Result.Should().BeOfType<OkObjectResult>();
        var okResult = result.Result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
        okResult.Value.Should().BeEquivalentTo(impactDto);
    }
}
