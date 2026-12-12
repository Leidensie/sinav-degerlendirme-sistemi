using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sds.Application.Raporlar;
using Sds.Domain.Dersler;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Altyapi;

/// <summary>
/// Gönderilmiş raporun dayandığı sınav değişince rapor Taslak'a döner (GEREKSINIMLER-v2 §4). Hangi işlemin içeriği değiştirdiği
/// <see cref="IslemAttribute"/> türünden anlaşılır; ders rotasındaki (<c>{dersId}</c>) başarılı istekler için çalışır.
/// </summary>
public class RaporTaslakFiltresi(RaporGonderimServisi raporlar, ILogger<RaporTaslakFiltresi> logger) : IAsyncActionFilter
{
    /// <summary>Raporun içeriğini değiştiren işlemler (yardımcı atama, sınav tarihi dışı her sınav işi).</summary>
    public static readonly IReadOnlySet<IslemTuru> IcerikDegistiren = new HashSet<IslemTuru>
    {
        IslemTuru.SinavOlusturma,
        IslemTuru.SinavSilme,
        IslemTuru.SinavGirisi,
        IslemTuru.CevapAnahtari,
        IslemTuru.Eslestirme,
        IslemTuru.NotDegisikligi,
        IslemTuru.EkNot,
        IslemTuru.OgrenmeCiktisi,
        IslemTuru.AdimTamamlama,
    };

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var islem = context.ActionDescriptor.EndpointMetadata.OfType<IslemAttribute>().FirstOrDefault();
        var sonuc = await next();
        if (islem is null || !IcerikDegistiren.Contains(islem.Tur)
            || !Guid.TryParse(context.RouteData.Values["dersId"] as string, out var dersId)
            || sonuc.Exception is not null && !sonuc.ExceptionHandled
            || sonuc.Result is ObjectResult { StatusCode: >= 400 } or StatusCodeResult { StatusCode: >= 400 })
        {
            return;
        }

        SinavTuru? tur = context.RouteData.Values["tur"] is string t && Enum.TryParse<SinavTuru>(t, true, out var x) ? x : null;
        try
        {
            await raporlar.TaslagaDondurAsync(dersId, tur, context.HttpContext.RequestAborted);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Rapor taslağa döndürülemedi ({DersId})", dersId);
        }
    }
}
