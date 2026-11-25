using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;

using Microsoft.Extensions.Options;

using Shared.Web.Email;

namespace Order.Api.Features.Emails;

// The three emails a customer gets about an order, each copied to the shop (OrderEmailOptions):
//   thank you        at checkout
//   payment received when the saga marks it paid
//   on its way       when the admin ships it, with the tracking link
public sealed class OrderEmails(IEmailSender sender, IOptions<EmailOptions> email, IOptions<OrderEmailOptions> copies)
{
    private static readonly CultureInfo Australia = CultureInfo.GetCultureInfo("en-AU");
    private static readonly HtmlEncoder Html = HtmlEncoder.Default;

    public static string TrackingUrl(string trackingNumber) =>
        $"https://auspost.com.au/mypost/track/details/{Uri.EscapeDataString(trackingNumber)}";

    public Task SendThankYouAsync(Domain.Order order, CancellationToken cancellationToken) =>
        SendAsync(
            order,
            $"{order.Customer.FirstName}, thank you for your order {order.OrderNumber}",
            "We have received your order. Pay by card or bank transfer from your order page; your items stay reserved until "
            + "we receive your payment, and we'll email you once it's through.",
            cancellationToken,
            // The customer's name stays out of the logs.
            logSubject: $"Thank you for your order {order.OrderNumber}"
        );

    public Task SendPaymentReceivedAsync(Domain.Order order, CancellationToken cancellationToken) =>
        SendAsync(
            order,
            $"Payment confirmation for order {order.OrderNumber}",
            "We have received your payment and are getting your order ready to ship.",
            cancellationToken
        );

    public Task SendShippedAsync(Domain.Order order, CancellationToken cancellationToken) =>
        SendAsync(
            order,
            $"Your order {order.OrderNumber} is on its way",
            $"""Your order is on its way. Tracking number: <b>{Html.Encode(order.TrackingNumber ?? "")}</b> (<a href="{Html.Encode(TrackingUrl(order.TrackingNumber ?? ""))}">track your parcel</a>).""",
            cancellationToken
        );

    // `message` is HTML; everything taken from the order is encoded here. logSubject replaces a subject with personal data
    // in the logs.
    private Task SendAsync(Domain.Order order, string subject, string message, CancellationToken cancellationToken, string? logSubject = null)
    {
        var orderUrl = $"{email.Value.ClientUrl.TrimEnd('/')}/order/{order.Id}";
        var body = new StringBuilder()
            .Append($"<p>Hi {Html.Encode(order.Customer.FirstName)},</p>")
            .Append($"<p>{message}</p>")
            .Append($"<p><b>Order {order.OrderNumber}</b></p><table>");

        foreach (var line in order.Lines)
        {
            body.Append($"<tr><td>{line.Quantity} × {Html.Encode(line.Name)}</td><td>{Money(line.Subtotal)}</td></tr>");
        }

        body.Append($"<tr><td>Subtotal</td><td>{Money(order.Subtotal)}</td></tr>")
            .Append($"<tr><td>GST</td><td>{Money(order.GstTax)}</td></tr>")
            .Append($"<tr><td>Shipping</td><td>{Money(order.ShippingFee)}</td></tr>")
            .Append($"<tr><td><b>Total</b></td><td><b>{Money(order.Total)}</b></td></tr></table>")
            .Append($"<p>Shipping to {Html.Encode(order.Customer.FullName)}, {Html.Encode(order.Customer.Formatted)}</p>")
            .Append($"""<p><a href="{Html.Encode(orderUrl)}">View your order</a></p>""");

        var options = copies.Value;

        return sender.SendAsync(
            new EmailMessage(order.Customer.Email, subject, body.ToString())
            {
                Cc = options.Cc, Bcc = options.Bcc, ReplyTo = options.ReplyTo, LogSubject = logSubject
            },
            cancellationToken
        );
    }

    private static string Money(decimal amount) => amount.ToString("C", Australia);
}
