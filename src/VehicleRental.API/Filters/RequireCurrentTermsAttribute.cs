using Microsoft.AspNetCore.Mvc.Filters;
using VehicleRental.API.Security;
using VehicleRental.API.Services;

namespace VehicleRental.API.Filters;

/// <summary>
/// Bloquea las acciones que modifican datos si el usuario no aceptó la versión vigente de los
/// Términos y la Política de Privacidad (responde 428 y la app muestra la pantalla de aceptación).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireCurrentTermsAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var method = context.HttpContext.Request.Method;
        var user = context.HttpContext.RequestServices.GetRequiredService<CurrentUser>();
        if (!HttpMethods.IsGet(method) && user.IdOrNull is { } userId && !user.IsAdmin)
        {
            var accounts = context.HttpContext.RequestServices.GetRequiredService<AccountService>();
            if (!await accounts.HasAcceptedCurrentTermsAsync(userId, context.HttpContext.RequestAborted))
            {
                throw new TermsAcceptanceRequiredException();
            }
        }

        await next();
    }
}
