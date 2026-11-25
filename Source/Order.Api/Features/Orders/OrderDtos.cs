using System.ComponentModel.DataAnnotations;

using Order.Api.Domain;

namespace Order.Api.Features.Orders;

public sealed record CartItem(Guid ProductId, [Range(1, 1000)] int Quantity);

public sealed record QuoteRequest([Required] IReadOnlyList<CartItem> Items);

public sealed record CheckoutRequest(
    [Required, MinLength(1, ErrorMessage = "Your cart is empty.")] IReadOnlyList<CartItem> Items,
    [Required] ShippingAddressRequest Customer
);

// Messages are shown next to each field of the Store's address form. Properties, not a positional record, so the
// attributes also work with Validator outside MVC.
public sealed record ShippingAddressRequest : IValidatableObject
{
    [Required(ErrorMessage = "FirstName is required"), MaxLength(100)] public string? FirstName { get; init; }

    [Required(ErrorMessage = "LastName is required"), MaxLength(100)] public string? LastName { get; init; }

    [Required(ErrorMessage = "Phone is required"), MaxLength(30), RegularExpression(@"^\d[\d ]*\d$", ErrorMessage = "Phone is not valid")]
    public string? Phone { get; init; }

    [Required(ErrorMessage = "Email is required"), MaxLength(320), EmailAddress(ErrorMessage = "Email is not valid")]
    public string? Email { get; init; }

    [Required(ErrorMessage = "Address is required"), MaxLength(200)] public string? Address { get; init; }

    [Required(ErrorMessage = "City/Suburb is required"), MaxLength(100)] public string? Location { get; init; }

    [Required(ErrorMessage = "Country is required")] public string? Country { get; init; }

    [Required(ErrorMessage = "State is required")] public string? State { get; init; }

    [Required(ErrorMessage = "PostCode is required")] public string? PostCode { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrEmpty(Country))
        {
            yield break;
        }

        if (!Domain.Country.All.TryGetValue(Country, out var country))
        {
            yield return new ValidationResult("Country is not valid", [nameof(Country)]);
            yield break;
        }

        if (!string.IsNullOrEmpty(State) && !country.States.ContainsKey(State))
        {
            yield return new ValidationResult("State is not valid for the selected country", [nameof(State)]);
        }

        if (!string.IsNullOrEmpty(PostCode) && !country.PostCode.IsMatch(PostCode.Trim()))
        {
            yield return new ValidationResult("PostCode is not valid for the selected country", [nameof(PostCode)]);
        }
    }

    public static ShippingAddressRequest From(ShippingAddress address) => new ()
    {
        FirstName = address.FirstName,
        LastName = address.LastName,
        Phone = address.Phone,
        Email = address.Email,
        Address = address.Address,
        Location = address.Location,
        Country = address.Country,
        State = address.State,
        PostCode = address.PostCode
    };

    // Call only after validation passed.
    public ShippingAddress ToDomain() => new (FirstName!, LastName!, Phone!, Email!, Address!, Location!, Country!, State!, PostCode!);
}

public sealed record CheckoutResponse(Guid OrderId);

// Available is set only in a quote: the units the customer can buy now, so the cart page can flag a short line. A placed
// order's lines leave it null.
public sealed record CartLine(
    Guid ProductId,
    string FriendlyUrl,
    string Name,
    string ProductImage,
    bool LargeItem,
    decimal UnitPrice,
    int Quantity,
    decimal Subtotal,
    int? Available = null
)
{
    public static CartLine From(OrderLine line) =>
        new (line.ProductId, line.FriendlyUrl, line.Name, line.ProductImage, line.LargeItem, line.UnitPrice, line.Quantity, line.Subtotal);
}

public sealed record CartQuote(IReadOnlyList<CartLine> Items, decimal Subtotal, decimal GstTax, decimal ShippingFee, decimal Total);

public sealed record OrderCustomer(string Name, string Phone, string Email, string ShippingAddress);

// Status: Submitted, AwaitingPayment, Paid, Rejected or Cancelled (the saga), then Shipped and Done (OrderStatus).
// The UI polls this after checkout and sends the customer to PaymentUrl once it appears.
public sealed record OrderResponse(
    Guid OrderId,
    int OrderNumber,
    string Status,
    string? TrackingNumber,
    string? PaymentUrl,
    string? FailureReason,
    DateTime CreatedOn,
    OrderCustomer Customer,
    IReadOnlyList<CartLine> Items,
    decimal Subtotal,
    decimal GstTax,
    decimal ShippingFee,
    decimal Total
);

public sealed class UnavailableProductsException() : Exception("Some products in your cart are no longer available. Please review your cart.");

public sealed class OutOfStockException(IEnumerable<string> names)
    : Exception($"Not enough stock for: {string.Join(", ", names)}. Please review your cart.");
