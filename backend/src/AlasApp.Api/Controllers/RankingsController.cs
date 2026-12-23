using AlasApp.Api.Models;
using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Rankings.Commands.SyncSurfScoresCircuit;
using AlasApp.Application.Rankings.Queries.GetRanking;
using AlasApp.Application.Rankings.Models;
using AlasApp.Application.Rankings.Queries.ListRankingCategories;
using AlasApp.Application.Rankings.Queries.ListRankingLeaders;
using System.Text.Json;
using Generated = AlasApp.AlasApi.Api.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace AlasApp.Api.Controllers;

[ApiController]
[Route("v1")]
public sealed class RankingsController(IRequestDispatcher dispatcher) : ControllerBase
{
    private static readonly JsonSerializerOptions LeadersJsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet("rankings")]
    [ProducesResponseType(typeof(Generated.RankingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Generated.RankingResponse>> GetRanking(
        [FromQuery] string categoryId,
        [FromQuery] int? year,
        [FromQuery] int? page,
        [FromQuery] int? limit,
        [FromQuery] string? circuitId,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new GetRankingQuery(ApiContractMapper.ParseGuid(categoryId, "categoryId"), year, page, limit, ApiContractMapper.ParseOptionalGuid(circuitId, "circuitId")),
            cancellationToken);

        return Ok(ApiContractMapper.ToContract(result));
    }

    [HttpGet("rankings/categories")]
    [ProducesResponseType(typeof(Generated.Response7), StatusCodes.Status200OK)]
    public async Task<ActionResult<Generated.Response7>> GetCategories([FromQuery] string? circuitId, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new ListRankingCategoriesQuery(ApiContractMapper.ParseOptionalGuid(circuitId, "circuitId")), cancellationToken);
        return Ok(ApiContractMapper.ToContract(result));
    }

    [HttpGet("rankings/leaders")]
    [ResponseCache(Duration = 60)]
    [ProducesResponseType(typeof(RankingLeadersDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLeaders([FromQuery] string? circuitId, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new ListRankingLeadersQuery(ApiContractMapper.ParseOptionalGuid(circuitId, "circuitId")), cancellationToken);
        return Content(JsonSerializer.Serialize(result, LeadersJsonOptions), "application/json");
    }

    [HttpPost("surfscores/sync/{circuitId}")]
    [ProducesResponseType(typeof(Generated.Response8), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Generated.Response8>> SyncCircuit(string circuitId, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new SyncSurfScoresCircuitCommand(ApiContractMapper.ParseGuid(circuitId, "circuitId")),
            cancellationToken);

        return Ok(ApiContractMapper.ToContract(result));
    }
}
