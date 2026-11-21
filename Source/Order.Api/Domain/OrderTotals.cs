namespace Order.Api.Domain;

public sealed record PricedLine(decimal UnitPrice, int Quantity, bool LargeItem);

// Pricing rules shared by the cart quote and placed orders. Every order is a GST invoice.
public sealed record OrderTotals(decimal Subtotal, decimal GstTax, decimal ShippingFee)
{
    public const decimal FreeShippingThreshold = 300m;
    public const decimal StandardShippingFee = 14m;
    public const decimal LargeItemShippingFee = 20m;
    private const decimal GstRate = 0.1m;

    public decimal Total => Subtotal + GstTax + ShippingFee;

    public static OrderTotals Calculate(IReadOnlyCollection<PricedLine> lines)
    {
        var subtotal = lines.Sum(line => line.UnitPrice * line.Quantity);

        var shippingFee = lines.Count == 0 || subtotal > FreeShippingThreshold ? 0
            : lines.Any(line => line.LargeItem) ? LargeItemShippingFee
            : StandardShippingFee;

        // To the cent, so the order saved, the total shown and the amount Stripe charges all agree.
        var gstTax = Math.Round(subtotal * GstRate, 2, MidpointRounding.AwayFromZero);

        return new OrderTotals(subtotal, gstTax, shippingFee);
    }
}
