using Microsoft.EntityFrameworkCore;

using Order.Api;
using Order.Api.Domain;
using Order.Api.Features.Orders;

using Shared.Encryption;

namespace Order.UnitTests;

internal static class TestData
{
    // Fixed keys: EF builds OrderDbContext's model (and its encryption converters) once per process.
    private static readonly DataKeyRing Keys = new ("v1", new Dictionary<string, byte[]> { ["v1"] = new byte[32] }, Enumerable.Repeat((byte)1, 32).ToArray());

    public static readonly FieldEncryptor Encryptor = new (Keys);

    public static readonly BlindIndex SearchIndex = new (Keys);

    public static OrderDbContext NewDb() =>
        new (new DbContextOptionsBuilder<OrderDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, Encryptor, SearchIndex);

    public static Product NewProduct(Guid id, string name = "Cable", decimal price = 25m, bool largeItem = false, bool published = true) =>
        new (id, name, price, name.ToLowerInvariant(), $"https://img/{id}.png", largeItem, published);

    public static Api.Domain.Order NewOrder(string firstName = "Ann", string postCode = "3034") =>
        new (Guid.NewGuid(), (Address(postCode: postCode) with { FirstName = firstName }).ToDomain(), [new OrderLine(NewProduct(Guid.NewGuid()), 1)]);

    public static ShippingAddressRequest Address(string country = "AU", string state = "VIC", string postCode = "3034", string email = "a@shop.test") =>
        new ()
        {
            FirstName = "Ann",
            LastName = "Lee",
            Phone = "481 815 959",
            Email = email,
            Address = "1 Main St",
            Location = "Avondale Heights",
            Country = country,
            State = state,
            PostCode = postCode
        };
}
