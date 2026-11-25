using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Shared.Contracts;
using Shared.Observability;
using Shared.UnitTests.Logging;

using Shouldly;

namespace Shared.UnitTests.Observability;

[TestClass]
public sealed class CorrelationLoggingTests
{
    private readonly CapturingLoggerProvider logs = new ();

    [TestMethod]
    public void BeginCorrelationScope_ShouldTagEveryLogLineInside_AndNoneAfter()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var logger = LoggerFactory.Create(logging => logging.AddProvider(logs)).CreateLogger("test");

        // Act
        using (logger.BeginCorrelationScope(orderId))
        {
            logger.LogInformation("inside");
        }

        logger.LogInformation("after");

        // Assert
        logs.ScopeOf("inside", CorrelationLogging.Key).ShouldBe(orderId.ToString());
        logs.ScopeOf("after", CorrelationLogging.Key).ShouldBeNull();
    }

    [TestMethod]
    public async Task CorrelationScope_ShouldTagTheAction_WithItsOrderIdRouteValue()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var (context, logger) = ActionContext(orderId.ToString());

        // Act
        await new CorrelationScopeAttribute().OnActionExecutionAsync(context, () => Next(context, logger));

        // Assert
        logs.ScopeOf("action ran", CorrelationLogging.Key).ShouldBe(orderId.ToString());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("not-a-guid")]
    public async Task CorrelationScope_ShouldStillRunTheAction_WithoutAnOrderId(string? routeValue)
    {
        // Arrange
        var (context, logger) = ActionContext(routeValue);

        // Act
        await new CorrelationScopeAttribute().OnActionExecutionAsync(context, () => Next(context, logger));

        // Assert
        logs.Lines.ShouldContain(line => line.Message == "action ran");
        logs.ScopeOf("action ran", CorrelationLogging.Key).ShouldBeNull();
    }

    [TestMethod]
    public void EveryMessageWithAnOrderId_ShouldBeAnOrderMessage()
    {
        // Arrange
        var messages = typeof(IOrderMessage).Assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false });

        // Act
        var forgotten = messages
            .Where(type => type.GetProperty(nameof(IOrderMessage.OrderId))?.PropertyType == typeof(Guid))
            .Where(type => !typeof(IOrderMessage).IsAssignableFrom(type))
            .Select(type => type.Name)
            .ToList();

        // Assert
        forgotten.ShouldBeEmpty("a message about an order must implement IOrderMessage to carry its correlation id");
    }

    private (ActionExecutingContext Context, ILogger Logger) ActionContext(string? orderId)
    {
        var services = new ServiceCollection().AddLogging(logging => logging.AddProvider(logs)).BuildServiceProvider();
        var routeData = new RouteData();

        if (orderId is not null)
        {
            routeData.Values[CorrelationScopeAttribute.RouteKey] = orderId;
        }

        var action = new ActionContext(new DefaultHttpContext { RequestServices = services }, routeData, new ActionDescriptor());
        var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());

        return (context, services.GetRequiredService<ILogger<CorrelationLoggingTests>>());
    }

    private static Task<ActionExecutedContext> Next(ActionExecutingContext context, ILogger logger)
    {
        logger.LogInformation("action ran");

        return Task.FromResult(new ActionExecutedContext(context, [], new object()));
    }
}
