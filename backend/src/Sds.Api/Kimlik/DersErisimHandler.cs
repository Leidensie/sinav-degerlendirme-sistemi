using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Sds.Application.Dersler;
using Sds.Application.Raporlar;
using Sds.Domain.Dersler;
using Sds.Domain.Raporlar;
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
/// <remarks>
/// Ek olarak (GEREKSINIMLER-v2 §4) bölüm başkanı kendi bölümünün, Dekanlık her bölümün gönderilmiş raporunu salt okunur açabilir:
/// yalnız GET ve yalnız raporun ekranları (ders başlığı, o sınavın analizi, dönem değerlendirmesi).
/// </remarks>
public class DersErisimHandler(DersServisi dersler, RaporGonderimServisi raporlar, IHttpContextAccessor httpContext) : AuthorizationHandler<DersErisimGereksinimi>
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
        if (!izinli && !requirement.SadeceSorumlu && http is not null && HttpMethods.IsGet(http.Request.Method)
            && (context.User.IsInRole(nameof(Rol.Dekanlik)) || context.User.IsInRole(nameof(Rol.BolumBaskani)))
            && RaporEkrani(http, dersId) is { } ekran)
        {
            izinli = await raporlar.OkunabilirMiAsync(
                dersId,
                Guid.TryParse(context.User.FindFirstValue(SdsClaimTipleri.Bolum), out var b) ? b : null,
                context.User.IsInRole(nameof(Rol.Dekanlik)),
                ekran.Tur,
                ekran.SinavTuru,
                http.RequestAborted);
        }

        if (izinli)
        {
            context.Succeed(requirement);
        }
    }

    /// <summary>
    /// Raporu okuyan için açık ekranlar: ders başlığı (herhangi bir gönderilmiş rapor yeter), sınavın kendisi ve analizi,
    /// dönem değerlendirmesi. Sihirbazın veri uçları (dosyalar, eşleştirme, not düzenleme…) kapalı kalır.
    /// </summary>
    private static (RaporTuru? Tur, SinavTuru? SinavTuru)? RaporEkrani(HttpContext http, Guid dersId)
    {
        var yol = http.Request.Path.Value ?? string.Empty;
        var kok = $"/api/dersler/{dersId}";
        if (!yol.StartsWith(kok, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var kalan = yol[kok.Length..].TrimEnd('/');
        if (kalan.Length == 0)
        {
            return (null, null);
        }

        if (kalan.StartsWith("/donem-degerlendirme", StringComparison.OrdinalIgnoreCase))
        {
            return (RaporTuru.DonemDegerlendirmesi, null);
        }

        var parcalar = kalan.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parcalar.Length >= 2 && parcalar[0] == "sinavlar" && Enum.TryParse<SinavTuru>(parcalar[1], true, out var tur)
            && (parcalar.Length == 2
                || parcalar[2] == "analiz"
                || (parcalar.Length >= 4 && parcalar[2] == "acik-uclu" && parcalar[3] == "analiz")))
        {
            return (RaporTuru.SinavAnalizi, tur);
        }

        return null;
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
