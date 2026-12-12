using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.IslemKayitlari;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers;

/// <summary>
/// İşlem kayıtları (GEREKSINIMLER-v2 §3). Kapsam isteyenin rolüyle sunucuda denetlenir: <c>Fakulte</c> yalnız Dekanlık,
/// <c>Bolum</c> yalnız bölüm başkanı (token'daki bölüm), <c>Kendi</c> öğretim elemanı ve yardımcı.
/// </summary>
[ApiController]
[Route("api/islem-kayitlari")]
public class IslemKayitlariController(IslemKaydiServisi servis) : ControllerBase
{
    [HttpGet]
    public Task<IslemKayitlariDto> Liste(
        [FromQuery] IslemKapsami kapsam,
        [FromQuery] DateOnly? baslangic,
        [FromQuery] DateOnly? bitis,
        [FromQuery] Guid? kullaniciId,
        [FromQuery] IslemTuru? tur,
        [FromQuery] Guid? dersId,
        CancellationToken ct) =>
        servis.ListeAsync(User.Isteyen(), kapsam, new IslemKaydiSuzgeci(baslangic, bitis, kullaniciId, tur, dersId), ct);

    [HttpGet("excel")]
    public async Task<FileContentResult> Excel(
        [FromQuery] IslemKapsami kapsam,
        [FromQuery] DateOnly? baslangic,
        [FromQuery] DateOnly? bitis,
        [FromQuery] Guid? kullaniciId,
        [FromQuery] IslemTuru? tur,
        [FromQuery] Guid? dersId,
        CancellationToken ct)
    {
        var dosya = await servis.ExcelAsync(User.Isteyen(), kapsam, new IslemKaydiSuzgeci(baslangic, bitis, kullaniciId, tur, dersId), ct);
        return File(dosya.Icerik, dosya.IcerikTuru, dosya.DosyaAdi);
    }
}
