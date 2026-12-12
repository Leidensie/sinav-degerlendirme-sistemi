using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Sds.Application.Auth;
using Sds.Application.Ortak;
using Sds.Application.YapayZeka;
using Sds.Domain;

namespace Sds.Api.Altyapi;

/// <summary>Servislerin fırlattığı bilinen hataları ProblemDetails yanıtına çevirir; mesaj <c>detail</c> alanındadır.</summary>
public class HataYakalayici(IProblemDetailsService problemDetails, ILogger<HataYakalayici> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (durum, baslik, mesaj) = exception switch
        {
            IsKuraliHatasi h => (StatusCodes.Status400BadRequest, "Geçersiz işlem", h.Message),
            YetkisizHatasi h => (StatusCodes.Status403Forbidden, "Yetkisiz işlem", h.Message),
            BulunamadiHatasi h => (StatusCodes.Status404NotFound, "Bulunamadı", h.Message),
            KimlikDogrulamaHatasi h => (StatusCodes.Status401Unauthorized, "Kimlik doğrulanamadı", h.Message),
            GirisKilitliHatasi h => (StatusCodes.Status429TooManyRequests, "Giriş geçici olarak engellendi", h.Message),
            YapayZekaHatasi h => (StatusCodes.Status503ServiceUnavailable, "Yapay zeka kullanılamadı", h.Message),
            _ => (StatusCodes.Status500InternalServerError, "Sunucu hatası", "Beklenmeyen bir hata oluştu."),
        };

        if (durum == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "İşlenmeyen hata");
        }

        if (exception is GirisKilitliHatasi kilit)
        {
            context.Response.Headers.RetryAfter = Math.Ceiling(kilit.KalanSure.TotalSeconds).ToString("0");
        }

        context.Response.StatusCode = durum;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = durum, Title = baslik, Detail = mesaj },
        });
    }
}
