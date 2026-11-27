using FluentValidation;
using GraphDev.Application.DTOs;
using GraphDev.Application.Services;
using Microsoft.AspNetCore.Mvc;
using AppValidationException = GraphDev.Application.Common.Exceptions.ValidationException;

namespace GraphDev.Api.Controllers;

/// <summary>
/// Dependency relation endpoints.
/// </summary>
public class DependenciesController(
    ITopologyService topologyService,
    IValidator<CreateDependencyRequest> validator) : BaseApiController
{
    /// <summary>
    /// Connects two microservices with a dependency relation.
    /// </summary>
    /// <param name="request">Dependency creation payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created or updated dependency edge.</returns>
    /// <response code="200">Dependency was connected successfully.</response>
    /// <response code="400">Payload validation failed or self-dependency requested.</response>
    /// <response code="404">Source or target service not found.</response>
    [HttpPost]
    [ProducesResponseType(typeof(DependencyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DependencyDto>> ConnectDependency(
        [FromBody] CreateDependencyRequest request,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new AppValidationException(validationResult.Errors);
        }

        var result = await topologyService.ConnectDependencyAsync(request, cancellationToken);
        return Ok(result);
    }
}
