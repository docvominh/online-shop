using Microsoft.AspNetCore.Mvc;

using Order.Api.Domain;

namespace Order.Api.Features.Countries;

public sealed record StateOption(string Code, string Name);

public sealed record CountryOption(string Code, string Name, string PhonePrefix, IReadOnlyList<StateOption> States);

// Countries the shop ships to, for the checkout address form.
[ApiController]
[Route("api/countries")]
[Produces("application/json")]
public class CountryController : ControllerBase
{
    private static readonly IReadOnlyList<CountryOption> Countries = Country.All
        .Select(c => new CountryOption(c.Key, c.Value.Name, c.Value.PhonePrefix, c.Value.States.Select(s => new StateOption(s.Key, s.Value)).ToList()))
        .ToList();

    [HttpGet]
    public IReadOnlyList<CountryOption> Get() => Countries;
}
