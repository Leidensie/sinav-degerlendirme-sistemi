using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.Ayarlar;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers.Yonetim;

/// <summary>Dekanlık › Notlandırma Yönetmeliği ve Optik Form Ayarları (GEREKSINIMLER §11, v2 §1).</summary>
[ApiController]
[Route("api/yonetim")]
[Authorize(Policy = Politikalar.Dekanlik)]
public class AyarlarController(AyarYonetimServisi servis) : ControllerBase
{
    [HttpGet("notlandirma")]
    public Task<NotlandirmaAyarlariDto> Notlandirma(CancellationToken ct) => servis.NotlandirmaAsync(ct);

    [Islem(IslemTuru.AyarDegisikligi, "Notlandırma yönetmeliği değiştirildi")]
    [HttpPut("notlandirma")]
    public Task<NotlandirmaAyarlariDto> NotlandirmaKaydet(NotlandirmaIstegi istek, CancellationToken ct) => servis.NotlandirmaKaydetAsync(istek, ct);

    [Islem(IslemTuru.AyarDegisikligi, "Harf notu şeması silindi")]
    [HttpDelete("notlandirma/semalar/{ad}")]
    public Task<NotlandirmaAyarlariDto> SemaSil(string ad, CancellationToken ct) => servis.SemaSilAsync(ad, ct);

    [HttpGet("optik-form")]
    public Task<OptikFormAyarlariDto> OptikForm(CancellationToken ct) => servis.OptikFormAsync(ct);

    [Islem(IslemTuru.AyarDegisikligi, "Optik form ayarları değiştirildi")]
    [HttpPut("optik-form")]
    public Task<OptikFormAyarlariDto> OptikFormKaydet(OptikFormIstegi istek, CancellationToken ct) => servis.OptikFormKaydetAsync(istek, ct);
}
