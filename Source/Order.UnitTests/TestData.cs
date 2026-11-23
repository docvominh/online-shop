using Microsoft.EntityFrameworkCore;

using Order.Api;
using Order.Api.Domain;
using Order.Api.Features.Orders;

namespace Order.UnitTests;

internal static class TestData
{
    public static OrderDbContext NewDb() =>
        new (new DbContextOptionsBuilder<OrderDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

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
