using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Shared.Observability;

// Tags an action's logs with the order it is about, taken from its {orderId} route value.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class CorrelationScopeAttribute : Attribute, IAsyncActionFilter
{
    public const string RouteKey = "orderId";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.RouteData.Values[RouteKey] is not string value || !Guid.TryParse(value, out var orderId))
        {
            await next();

            return;
        }

        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<CorrelationScopeAttribute>>();

        using (logger.BeginCorrelationScope(orderId))
        {
            await next();
        }
    }
}
