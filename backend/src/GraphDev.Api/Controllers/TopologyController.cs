using GraphDev.Application.DTOs;
using GraphDev.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace GraphDev.Api.Controllers;

/// <summary>
/// Manages high-level architectural topology graph queries.
/// </summary>
public class TopologyController(ITopologyService topologyService) : BaseApiController
{
    /// <summary>
    /// Retrieves the complete network graph including all microservice nodes and dependency edges.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Graph topology object containing nodes and edges.</returns>
    /// <response code="200">Returns the complete topology graph.</response>
    [HttpGet]
    [ProducesResponseType(typeof(TopologyGraphDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TopologyGraphDto>> GetTopology(CancellationToken cancellationToken)
    {
        var graph = await topologyService.GetTopologyGraphAsync(cancellationToken);
        return Ok(graph);
    }
}
