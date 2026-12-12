using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sds.Application.Dersler;

namespace Sds.Api.Altyapi;

/// <summary>
/// Arşivlenmiş dönemin dersleri salt okunurdur (GEREKSINIMLER-v2 §1): rotasında <c>{dersId}</c> olan ve veri değiştiren (GET/HEAD dışı)
/// her istek 409 alır. Okuma ve rapor indirme açık kalır.
/// </summary>
public class ArsivFiltresi(IDersDeposu dersler) : IAsyncActionFilter
{
    public const string Mesaj = "Bu dersin dönemi arşivlenmiş; kayıtlar salt okunur.";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (!HttpMethods.IsGet(http.Request.Method)
            && !HttpMethods.IsHead(http.Request.Method)
            && Guid.TryParse(context.RouteData.Values["dersId"] as string, out var dersId)
            && await dersler.SaltOkunurMuAsync(dersId, http.RequestAborted))
        {
            context.Result = new ObjectResult(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Salt okunur dönem", Detail = Mesaj })
            {
                StatusCode = StatusCodes.Status409Conflict,
            };
            return;
        }

        await next();
    }
}
