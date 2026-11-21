namespace Order.Api.Domain;

// Who the order goes to, as entered at checkout. Validated by CheckoutRequest before it gets here.
public sealed class ShippingAddress
{
    private ShippingAddress() { } // For EF Core.

    public ShippingAddress(
        string firstName,
        string lastName,
        string phone,
        string email,
        string address,
        string location,
        string country,
        string state,
        string postCode
    )
    {
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Phone = phone.Trim();
        Email = email.Trim();
        Address = address.Trim();
        Location = location.Trim();
        Country = country;
        State = state;
        PostCode = postCode.Trim();
    }

    public string FirstName { get; private init; } = null!;

    public string LastName { get; private init; } = null!;

    // Without the country's prefix, e.g. 481 815 959.
    public string Phone { get; private init; } = null!;

    public string Email { get; private init; } = null!;

    public string Address { get; private init; } = null!;

    // City or suburb.
    public string Location { get; private init; } = null!;

    // Country and state codes, e.g. AU and VIC.
    public string Country { get; private init; } = null!;

    public string State { get; private init; } = null!;

    public string PostCode { get; private init; } = null!;

    public string FullName => $"{FirstName} {LastName}";

    public string FullPhone => Domain.Country.All.TryGetValue(Country, out var country) ? $"{country.PhonePrefix} {Phone}" : Phone;

    // One line, e.g. "1 Main St, Avondale Heights, VIC 3034, Australia".
    public string Formatted => $"{Address}, {Location}, {State} {PostCode}, {CountryName}";

    private string CountryName => Domain.Country.All.TryGetValue(Country, out var country) ? country.Name : Country;
}
