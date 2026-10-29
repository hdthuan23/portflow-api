using Microsoft.AspNetCore.Mvc;
using PortFlow.Identity.Api;
using PortFlow.Shared.Security;

namespace PortFlow.Volume;

[ApiController, Route("api/v1/volume-periods")]
public sealed class VolumeController(VolumeService service) : ControllerBase
{
    [HttpPost, RequirePermission(Permission.VOLUME_RECORD)]
    public Task<PeriodResponse> Create(CreatePeriodRequest request) => service.CreateAsync(request, null, HttpContext.RequestAborted);
    [HttpGet("{id:guid}"), RequirePermission(Permission.VOLUME_READ)]
    public async Task<ActionResult<PeriodResponse>> Get(Guid id) => (await service.GetAsync(id, HttpContext.RequestAborted)) is { } p ? Ok(p) : NotFound();
    [HttpPost("{id:guid}/records:batch"), RequirePermission(Permission.VOLUME_RECORD)]
    public Task<BatchResult> Records(Guid id, IReadOnlyList<RecordRequest> request) => service.AddRecordsAsync(id, request, HttpContext.RequestAborted);
    [HttpPost("{id:guid}/lock"), RequirePermission(Permission.VOLUME_LOCK)]
    public Task<PeriodResponse> Lock(Guid id) => service.LockAsync(id, Guid.Empty, HttpContext.RequestAborted);
    [HttpPost("{id:guid}/reopen"), RequirePermission(Permission.VOLUME_REOPEN_PERIOD)]
    public Task<PeriodResponse> Reopen(Guid id, [FromBody] ReopenRequest request) => service.ReopenAsync(id, Guid.Empty, request.Reason, HttpContext.RequestAborted);
    [HttpPost("{id:guid}/holds"), RequirePermission(Permission.PAYMENT_SHEET_SUBMIT)]
    public async Task<IActionResult> Hold(Guid id, HoldRequest request) { await service.AcquireHoldAsync(id, request.SheetId, request.ExpectedLockSeq, HttpContext.RequestAborted); return Ok(); }
    [HttpDelete("{id:guid}/holds/{sheetId:guid}"), RequirePermission(Permission.PAYMENT_SHEET_SUBMIT)]
    public async Task<IActionResult> ReleaseHold(Guid id, Guid sheetId) { await service.ReleaseHoldAsync(id, sheetId, HttpContext.RequestAborted); return NoContent(); }
    public sealed record ReopenRequest(string Reason);
    public sealed record HoldRequest(Guid SheetId, int ExpectedLockSeq);
}
