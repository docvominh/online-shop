using MassTransit;

using Microsoft.EntityFrameworkCore;

using Order.Api.Features.Orders;
using Order.Api.Saga;

using Shared.Contracts;
using Shared.Encryption;
using Shared.Observability;

namespace Order.Api.Features.Manage;

// The admin's order pages. Every method returns null for an unknown or deleted order and throws
// InvalidOperationException when the order's status doesn't allow the change.
public interface IManagerOrderService
{
    public const int MaxResults = 100;

    // Newest first, at most MaxResults. Matches the order number, the customer's full name, email or phone exactly (any case
    // or spacing; they are encrypted, so only their blind index hashes can be compared), or part of the suburb, state or
    // post code.
    public Task<List<ManagedOrderSummary>> SearchAsync(string? search, CancellationToken cancellationToken);

    public Task<ManagedOrder?> GetAsync(int orderNumber, CancellationToken cancellationToken);

    public Task<ManagedOrder?> ChangeShippingAddressAsync(int orderNumber, ShippingAddressRequest address, CancellationToken cancellationToken);

    // Only a paid order ships. The customer is emailed the first time; later calls correct the tracking number.
    public Task<ManagedOrder?> ShipAsync(int orderNumber, string trackingNumber, CancellationToken cancellationToken);

    public Task<ManagedOrder?> CompleteAsync(int orderNumber, CancellationToken cancellationToken);

    // The admin checked the bank account: the customer's transfer arrived. Only an order awaiting payment; the saga then
    // marks it Paid as a card payment would (stock sold, payment email), so the returned status changes a moment later.
    public Task<ManagedOrder?> MarkPaidAsync(int orderNumber, CancellationToken cancellationToken);

    // Hides the order from the admin list. An unpaid order is cancelled: the saga closes its payment link and releases
    // its stock. A paid order that hasn't shipped releases its stock too (the parcel never left; refund the customer
    // yourself). A shipped order only hides. False when there is no such order.
    public Task<bool> DeleteAsync(int orderNumber, CancellationToken cancellationToken);

    // Paid orders' totals per month of the year (January first), in the business's time zone. Deleted orders count:
    // the money was received.
    public Task<decimal[]> RevenueAsync(int year, CancellationToken cancellationToken);
}

public sealed class ManagerOrderService(
    OrderDbContext db,
    BlindIndex index,
    IPublishEndpoint publishEndpoint,
    TimeProvider time,
    ILogger<ManagerOrderService> logger
) : IManagerOrderService
{
    // The business is in Melbourne; an order placed on 1 March at 9am there is March revenue.
    public static readonly TimeZoneInfo BusinessTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Australia/Melbourne");

    public async Task<List<ManagedOrderSummary>> SearchAsync(string? search, CancellationToken cancellationToken)
    {
        var query = db.Orders.AsNoTracking().Where(o => !o.Deleted);
        var term = search?.Trim().ToLower();

        if (!string.IsNullOrEmpty(term))
        {
            var number = int.TryParse(term, out var parsed) ? parsed : -1;
            var email = index.Email(term);
            var name = index.Name(term);
            // A term without digits would hash like an empty phone number. "" matches no hash; null would become
            // IS NULL and match every row without one.
            var phone = term.Any(char.IsAsciiDigit) ? index.Phone(term) : "";

            query = query.Where(o =>
                o.OrderNumber == number
                || EF.Property<string>(o.Customer, OrderDbContext.EmailHash) == email
                || EF.Property<string>(o.Customer, OrderDbContext.NameHash) == name
                || EF.Property<string>(o.Customer, OrderDbContext.PhoneHash) == phone
                || o.Customer.Location.ToLower().Contains(term)
                || o.Customer.State.ToLower().Contains(term)
                || o.Customer.PostCode.ToLower().Contains(term)
            );
        }

        var orders = await query.OrderByDescending(o => o.CreatedOn).Take(IManagerOrderService.MaxResults).ToListAsync(cancellationToken);
        var ids = orders.Select(o => o.Id).ToList();
        var states = await db.OrderStates.AsNoTracking().Where(s => ids.Contains(s.CorrelationId)).ToDictionaryAsync(s => s.CorrelationId, cancellationToken);

        return orders.Select(o => new ManagedOrderSummary(
                    o.OrderNumber,
                    o.Id,
                    o.CreatedOn,
                    OrderStatus.Of(o, states.GetValueOrDefault(o.Id)),
                    o.Customer.FullName,
                    o.Customer.Email,
                    o.Customer.Formatted,
                    o.Lines.Select(l => new OrderItemSummary(l.Name, l.Quantity)).ToList(),
                    o.Total
                )
            )
            .ToList();
    }

    public async Task<ManagedOrder?> GetAsync(int orderNumber, CancellationToken cancellationToken) =>
        await FindAsync(orderNumber, cancellationToken) is { } order ? await ToManagedAsync(order, cancellationToken) : null;

    public Task<ManagedOrder?> ChangeShippingAddressAsync(int orderNumber, ShippingAddressRequest address, CancellationToken cancellationToken) =>
        ChangeAsync(orderNumber, (order, _) => order.ChangeShippingAddress(address.ToDomain()), cancellationToken);

    public Task<ManagedOrder?> ShipAsync(int orderNumber, string trackingNumber, CancellationToken cancellationToken) =>
        ChangeAsync(
            orderNumber,
            async (order, state) =>
            {
                if (state?.CurrentState != OrderStatus.Paid)
                {
                    throw new InvalidOperationException("Only a paid order can be shipped.");
                }

                if (order.Ship(trackingNumber, time.GetUtcNow().UtcDateTime))
                {
                    // Go to the outbox and are saved with the order, so the units leave the warehouse and the customer
                    // is emailed if and only if the order shipped, once.
                    await publishEndpoint.Publish(new ConfirmStock(order.Id), cancellationToken);
                    await publishEndpoint.Publish(new OrderShipped(order.Id), cancellationToken);
                    logger.LogInformation("Order {OrderNumber} shipped by the admin, tracking {TrackingNumber}", order.OrderNumber, order.TrackingNumber);
                }
            },
            cancellationToken
        );

    public Task<ManagedOrder?> CompleteAsync(int orderNumber, CancellationToken cancellationToken) =>
        ChangeAsync(
            orderNumber,
            (order, _) =>
            {
                var alreadyDone = order.CompletedOn is not null;
                order.Complete(time.GetUtcNow().UtcDateTime);

                if (!alreadyDone)
                {
                    logger.LogInformation("Order {OrderNumber} marked done by the admin", order.OrderNumber);
                }
            },
            cancellationToken
        );

    public Task<ManagedOrder?> MarkPaidAsync(int orderNumber, CancellationToken cancellationToken) =>
        ChangeAsync(
            orderNumber,
            async (order, state) =>
            {
                if (state?.CurrentState != "AwaitingPayment")
                {
                    throw new InvalidOperationException("Only an order awaiting payment can be marked paid.");
                }

                await publishEndpoint.Publish(new MarkOrderPaid(order.Id), cancellationToken);
                logger.LogInformation("Order {OrderNumber} marked paid by the admin (bank transfer)", order.OrderNumber);
            },
            cancellationToken
        );

    public async Task<bool> DeleteAsync(int orderNumber, CancellationToken cancellationToken)
    {
        if (await FindAsync(orderNumber, cancellationToken) is not { } order)
        {
            return false;
        }

        using var scope = logger.BeginCorrelationScope(order.Id);
        order.Delete();
        // Saved with the order through the outbox; the saga decides whether there is anything to cancel.
        await publishEndpoint.Publish(new CancelOrder(order.Id), cancellationToken);

        if (order.ShippedOn is null && (await StateAsync(order.Id, cancellationToken))?.CurrentState == OrderStatus.Paid)
        {
            await publishEndpoint.Publish(new ReleaseStock(order.Id), cancellationToken);
            logger.LogInformation("Order {OrderNumber} deleted by the admin before shipping: its stock is released", order.OrderNumber);
        }
        else
        {
            logger.LogInformation("Order {OrderNumber} deleted by the admin", order.OrderNumber);
        }

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<decimal[]> RevenueAsync(int year, CancellationToken cancellationToken)
    {
        // A day either side covers the time zone offset; the exact month is worked out below.
        var from = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(-1);
        var to = new DateTime(year, 12, 31, 0, 0, 0, DateTimeKind.Utc).AddDays(2);

        var paid = await db.Orders
            .Where(o => o.CreatedOn >= from
                && o.CreatedOn < to
                && db.OrderStates.Any(s => s.CorrelationId == o.Id && s.CurrentState == OrderStatus.Paid))
            .Select(o => new { o.CreatedOn, o.Total })
            .ToListAsync(cancellationToken);

        var months = new decimal[12];

        foreach (var order in paid)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(order.CreatedOn, DateTimeKind.Utc), BusinessTimeZone);

            if (local.Year == year)
            {
                months[local.Month - 1] += order.Total;
            }
        }

        return months;
    }

    private async Task<ManagedOrder?> ChangeAsync(int orderNumber, Func<Domain.Order, OrderState?, Task> change, CancellationToken cancellationToken)
    {
        if (await FindAsync(orderNumber, cancellationToken) is not { } order)
        {
            return null;
        }

        using var scope = logger.BeginCorrelationScope(order.Id);
        var state = await StateAsync(order.Id, cancellationToken);
        await change(order, state);
        await db.SaveChangesAsync(cancellationToken);

        return ToManaged(order, state);
    }

    private Task<ManagedOrder?> ChangeAsync(int orderNumber, Action<Domain.Order, OrderState?> change, CancellationToken cancellationToken) =>
        ChangeAsync(
            orderNumber,
            (order, state) =>
            {
                change(order, state);

                return Task.CompletedTask;
            },
            cancellationToken
        );

    private Task<Domain.Order?> FindAsync(int orderNumber, CancellationToken cancellationToken) =>
        db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber && !o.Deleted, cancellationToken);

    private Task<OrderState?> StateAsync(Guid orderId, CancellationToken cancellationToken) =>
        db.OrderStates.AsNoTracking().FirstOrDefaultAsync(s => s.CorrelationId == orderId, cancellationToken);

    private async Task<ManagedOrder> ToManagedAsync(Domain.Order order, CancellationToken cancellationToken) =>
        ToManaged(order, await StateAsync(order.Id, cancellationToken));

    private static ManagedOrder ToManaged(Domain.Order order, OrderState? state) => new (
        order.OrderNumber,
        order.Id,
        order.CreatedOn,
        OrderStatus.Of(order, state),
        state?.FailureReason,
        order.TrackingNumber,
        order.ShippedOn,
        order.CompletedOn,
        ShippingAddressRequest.From(order.Customer),
        order.Lines.Select(CartLine.From).ToList(),
        order.Subtotal,
        order.GstTax,
        order.ShippingFee,
        order.Total
    );
}
