using FluentValidation;
using GraphDev.Application.DTOs;
using GraphDev.Application.Services;
using Microsoft.AspNetCore.Mvc;
using AppValidationException = GraphDev.Application.Common.Exceptions.ValidationException;

namespace GraphDev.Api.Controllers;

/// <summary>
/// Microservice management endpoints.
/// </summary>
public class ServicesController(
    ITopologyService topologyService,
    IValidator<CreateServiceRequest> validator) : BaseApiController
{
    /// <summary>
    /// Registers a new microservice or updates an existing microservice node definition.
    /// </summary>
    /// <param name="request">Microservice payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The registered or updated microservice.</returns>
    /// <response code="200">The service was successfully registered or updated.</response>
    /// <response code="400">The request payload failed validation.</response>
    [HttpPost]
    [ProducesResponseType(typeof(ServiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ServiceDto>> RegisterOrUpdateService(
        [FromBody] CreateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new AppValidationException(validationResult.Errors);
        }

        var result = await topologyService.RegisterOrUpdateServiceAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Recursively calculates and retrieves all downstream services affected if the specified service fails.
    /// </summary>
    /// <param name="id">Target service identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Impact analysis detailing blast radius and affected consumer chain.</returns>
    /// <response code="200">Returns the recursive downstream impact tree.</response>
    /// <response code="404">If the specified service does not exist.</response>
    [HttpGet("{id:guid}/impact-analysis")]
    [ProducesResponseType(typeof(DownstreamImpactDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DownstreamImpactDto>> GetImpactAnalysis(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await topologyService.AnalyzeDownstreamImpactAsync(id, cancellationToken);
        return Ok(result);
    }
}
