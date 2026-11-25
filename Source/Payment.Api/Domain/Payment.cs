namespace Payment.Api.Domain;

public enum PaymentStatus
{
    Pending,
    Paid,
    Failed
}

// The order's current Stripe Checkout session. One row per order: when a session ends unpaid and the customer tries
// again, the row is reopened with the new session, and events for the old one no longer match it.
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

    public string SessionId { get; private set; }

    public string Url { get; private set; }

    public PaymentStatus Status { get; private set; }

    public string? PaymentIntentId { get; private set; }

    // When the current session was opened.
    public DateTime CreatedOn { get; private set; }

    // A new session after the last one ended unpaid. A paid payment can't be reopened.
    public void Reopen(string sessionId, string url)
    {
        if (Status == PaymentStatus.Paid)
        {
            throw new InvalidOperationException("The order is already paid.");
        }

        SessionId = sessionId;
        Url = url;
        Status = PaymentStatus.Pending;
        CreatedOn = DateTime.UtcNow;
    }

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
