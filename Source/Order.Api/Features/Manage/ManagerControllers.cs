using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Order.Api.Features.Orders;

using Shared.Web;

namespace Order.Api.Features.Manage;

// The Admin app's order pages. 404 for an unknown or deleted order; 409 when its status doesn't allow the change.
[ApiController]
[Route("api/manager/orders")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class ManagerOrderController(IManagerOrderService orderService) : ControllerBase
{
    [HttpGet]
    public Task<List<ManagedOrderSummary>> Search([FromQuery] string? search, CancellationToken cancellationToken) =>
        orderService.SearchAsync(search, cancellationToken);

    [HttpGet("{orderNumber:int}")]
    public async Task<ActionResult<ManagedOrder>> Get(int orderNumber, CancellationToken cancellationToken) =>
        await orderService.GetAsync(orderNumber, cancellationToken) is { } order ? order : NotFound();

    [HttpPut("{orderNumber:int}/address")]
    public Task<ActionResult<ManagedOrder>> ChangeAddress(int orderNumber, ShippingAddressRequest request, CancellationToken cancellationToken) =>
        ChangeAsync(() => orderService.ChangeShippingAddressAsync(orderNumber, request, cancellationToken));

    [HttpPost("{orderNumber:int}/ship")]
    public Task<ActionResult<ManagedOrder>> Ship(int orderNumber, ShipOrderRequest request, CancellationToken cancellationToken) =>
        ChangeAsync(() => orderService.ShipAsync(orderNumber, request.TrackingNumber, cancellationToken));

    [HttpPost("{orderNumber:int}/complete")]
    public Task<ActionResult<ManagedOrder>> Complete(int orderNumber, CancellationToken cancellationToken) =>
        ChangeAsync(() => orderService.CompleteAsync(orderNumber, cancellationToken));

    // A bank transfer arrived. 409 unless the order is awaiting payment.
    [HttpPost("{orderNumber:int}/mark-paid")]
    public Task<ActionResult<ManagedOrder>> MarkPaid(int orderNumber, CancellationToken cancellationToken) =>
        ChangeAsync(() => orderService.MarkPaidAsync(orderNumber, cancellationToken));

    [HttpDelete("{orderNumber:int}")]
    public async Task<IActionResult> Delete(int orderNumber, CancellationToken cancellationToken) =>
        await orderService.DeleteAsync(orderNumber, cancellationToken) ? NoContent() : NotFound();

    private async Task<ActionResult<ManagedOrder>> ChangeAsync(Func<Task<ManagedOrder?>> change)
    {
        try
        {
            return await change() is { } order ? order : NotFound();
        }
        catch (InvalidOperationException e)
        {
            return Problem(e.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }
}

[ApiController]
[Route("api/manager/revenue")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class ManagerReportController(IManagerOrderService orderService) : ControllerBase
{
    // Paid orders' totals per month, January first.
    [HttpGet]
    public Task<decimal[]> Revenue([FromQuery, Range(2000, 2100)] int year, CancellationToken cancellationToken) =>
        orderService.RevenueAsync(year, cancellationToken);
}
