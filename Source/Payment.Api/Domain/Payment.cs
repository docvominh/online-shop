namespace Payment.Api.Domain;

public enum PaymentStatus
{
    Pending,
    Paid,
    Failed
}

// The Stripe Checkout session opened for an order. One per order.
public class Payment
{
    public Payment(Guid orderId, string sessionId, string url)
    {
        OrderId = orderId;
        SessionId = sessionId;
        Url = url;
        Status = PaymentStatus.Pending;
        CreatedOn = DateTime.UtcNow;
    }

    public Guid OrderId { get; private init; }

    public string SessionId { get; private init; }

    public string Url { get; private init; }

    public PaymentStatus Status { get; private set; }

    public string? PaymentIntentId { get; private set; }

    public DateTime CreatedOn { get; private init; }

    // Both return false when the payment was already settled, e.g. Stripe delivered the same webhook twice.
    public bool MarkPaid(string paymentIntentId)
    {
        if (Status != PaymentStatus.Pending)
        {
            return false;
        }

        Status = PaymentStatus.Paid;
        PaymentIntentId = paymentIntentId;

        return true;
    }

    public bool MarkFailed()
    {
        if (Status != PaymentStatus.Pending)
        {
            return false;
        }

        Status = PaymentStatus.Failed;

        return true;
    }
}
