using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Sds.Application.Dersler;

namespace Sds.Api.Kimlik;

public class DersErisimGereksinimi : IAuthorizationRequirement
{
    /// <summary>Ders kimliğinin okunduğu rota parametresi.</summary>
    public const string RotaParametresi = "dersId";
}

/// <summary>
/// Ders erişim yetkisinin denetlendiği tek yer (GEREKSINIMLER §3): kullanıcı rotadaki <c>{dersId}</c> dersinin
/// eğitmeni olmalıdır. Ders yoksa da erişim reddedilir (403); böylece başkasının dersinin varlığı belli olmaz.
/// Sınav uçları da rotada <c>{dersId}</c> taşır (<c>/api/dersler/{dersId}/sinavlar/...</c>) ve bu handler'dan geçer.
/// </summary>
public class DersErisimHandler(DersServisi dersler, IHttpContextAccessor httpContext) : AuthorizationHandler<DersErisimGereksinimi>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, DersErisimGereksinimi requirement)
    {
        var http = context.Resource as HttpContext ?? httpContext.HttpContext;
        var dersMetni = http?.GetRouteValue(DersErisimGereksinimi.RotaParametresi) as string;

        if (Guid.TryParse(dersMetni, out var dersId)
            && Guid.TryParse(context.User.FindFirstValue(SdsClaimTipleri.KullaniciId), out var kullaniciId)
            && await dersler.ErisebilirMiAsync(dersId, kullaniciId, http?.RequestAborted ?? default))
        {
            context.Succeed(requirement);
        }
    }
}
