using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Sds.Application.Dersler;
using Sds.Domain.Kullanicilar;

namespace Sds.Api.Kimlik;

/// <param name="SadeceSorumlu">true ise yalnız dersin eğitmeni geçer (yardımcı geçemez).</param>
public record DersErisimGereksinimi(bool SadeceSorumlu) : IAuthorizationRequirement
{
    /// <summary>Ders kimliğinin okunduğu rota parametresi.</summary>
    public const string RotaParametresi = "dersId";
}

/// <summary>
/// Ders erişim yetkisinin denetlendiği tek yer (GEREKSINIMLER-v2 §1): kullanıcı rotadaki <c>{dersId}</c> dersinin eğitmeni
/// (öğretim elemanı rolüyle) ya da yardımcısı (yardımcı rolüyle) olmalıdır; <see cref="DersErisimGereksinimi.SadeceSorumlu"/> uçlarında
/// yalnız eğitmen. Ders yoksa da erişim reddedilir (403); böylece başkasının dersinin varlığı belli olmaz.
/// </summary>
public class DersErisimHandler(DersServisi dersler, IHttpContextAccessor httpContext) : AuthorizationHandler<DersErisimGereksinimi>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, DersErisimGereksinimi requirement)
    {
        var http = context.Resource as HttpContext ?? httpContext.HttpContext;
        var dersMetni = http?.GetRouteValue(DersErisimGereksinimi.RotaParametresi) as string;
        if (!Guid.TryParse(dersMetni, out var dersId)
            || !Guid.TryParse(context.User.FindFirstValue(SdsClaimTipleri.KullaniciId), out var kullaniciId))
        {
            return;
        }

        var rol = await dersler.ErisimAsync(dersId, kullaniciId, http?.RequestAborted ?? default);
        var izinli = rol switch
        {
            DersteRol.Egitmen => context.User.IsInRole(nameof(Rol.OgretimElemani)),
            DersteRol.Yardimci => !requirement.SadeceSorumlu && context.User.IsInRole(nameof(Rol.Yardimci)),
            _ => false,
        };
        if (izinli)
        {
            context.Succeed(requirement);
        }
    }
}

public class BolumErisimGereksinimi : IAuthorizationRequirement
{
    public const string RotaParametresi = "bolumId";
}

/// <summary>
/// Bölüm kapsamı (GEREKSINIMLER-v2 §1): kullanıcı bölüm başkanı olmalı ve token'daki bölümü rotadaki <c>{bolumId}</c> ile aynı olmalıdır.
/// Rol ya da bölüm değişince güvenlik damgası yenilendiği için token'daki değerler güncel kabul edilir. Bölüm içindeki kaydın
/// (kullanıcı, ders) o bölüme ait olduğu serviste denetlenir.
/// </summary>
public class BolumErisimHandler(IHttpContextAccessor httpContext) : AuthorizationHandler<BolumErisimGereksinimi>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, BolumErisimGereksinimi requirement)
    {
        var http = context.Resource as HttpContext ?? httpContext.HttpContext;
        var rotadaki = http?.GetRouteValue(BolumErisimGereksinimi.RotaParametresi) as string;
        if (Guid.TryParse(rotadaki, out var bolumId)
            && context.User.IsInRole(nameof(Rol.BolumBaskani))
            && Guid.TryParse(context.User.FindFirstValue(SdsClaimTipleri.Bolum), out var kendi)
            && kendi == bolumId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
