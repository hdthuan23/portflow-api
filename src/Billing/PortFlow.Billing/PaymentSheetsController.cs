using Microsoft.AspNetCore.Mvc;
using PortFlow.Shared.Idempotency;
using PortFlow.Shared.Security;

namespace PortFlow.Billing;

[ApiController]
[Route("api/v1/payment-sheets")]
public sealed class PaymentSheetsController(BillingService billing, ICurrentUserProvider users) : ControllerBase
{
    [HttpGet]
    [RequirePermission("PaymentSheet.Read")]
    public Task<PortFlow.Shared.Web.PageResponse<SheetRow>> List([FromQuery] string? status,
        [FromQuery] int page = 0, [FromQuery] int size = 20) =>
        billing.ListAsync(status, page, size, HttpContext.RequestAborted);

    [HttpGet("{id:guid}")]
    [RequirePermission("PaymentSheet.Read")]
    public Task<SheetDetail> Detail(Guid id) => billing.DetailAsync(id, HttpContext.RequestAborted);

    [HttpPost]
    [RequirePermission("PaymentSheet.Create")]
    [Idempotent]
    public async Task<ActionResult<SheetDetail>> Create([FromBody] CreateSheetRequest request)
    {
        var created = await billing.CreateAsync(request, users.Current().Id, HttpContext.RequestAborted);
        return CreatedAtAction(nameof(Detail), new { id = created.Sheet.Id }, created);
    }
}
