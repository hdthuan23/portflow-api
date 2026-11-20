using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using PortFlow.Pricing.Application;

namespace PortFlow.Pricing.Web;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class CatalogController(CatalogService service) : ControllerBase
{
    [HttpGet("service-groups")]
    public async Task<IActionResult> Groups(CancellationToken ct) => Ok(await service.GroupsAsync(ct));

    [HttpGet("services")]
    public async Task<IActionResult> Services([FromQuery] string? groupCode, [FromQuery] bool? active,
                                              [FromQuery] string? q,
                                              CancellationToken ct) => Ok(await service.ServicesAsync(groupCode, active,
                                                                                                      q, ct));
}
