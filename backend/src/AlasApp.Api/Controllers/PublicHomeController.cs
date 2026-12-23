using System.Text.Json;
using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Home.Models;
using AlasApp.Application.Home.Queries.GetPublicHomeConfig;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlasApp.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("v1/public/home-config")]
public sealed class PublicHomeController(IRequestDispatcher dispatcher) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet]
    [ResponseCache(Duration = 60)]
    [ProducesResponseType(typeof(PublicHomeConfigDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new GetPublicHomeConfigQuery(), cancellationToken);
        return Content(JsonSerializer.Serialize(result, JsonOptions), "application/json");
    }
}
