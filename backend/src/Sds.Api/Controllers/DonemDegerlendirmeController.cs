using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.DonemDegerlendirme;
using Sds.Domain;
using Sds.Domain.Sinavlar;

namespace Sds.Api.Controllers;

/// <summary>
/// Dönem değerlendirmesi (GEREKSINIMLER §9.4, §10): rapor, kural snapshot'ını yenileme ve GANO girişi.
/// Yetki rotadaki <c>{dersId}</c> üzerinden <see cref="DersErisimHandler"/>'da denetlenir.
/// </summary>
[ApiController]
[Route("api/dersler/{dersId:guid}/donem-degerlendirme")]
[Authorize(Policy = Politikalar.DersErisimi)]
public class DonemDegerlendirmeController(DonemDegerlendirmeServisi donem) : ControllerBase
{
    private const long IstekSiniri = SinavDosyasi.EnBuyukBoyut + 1024 * 1024;

    /// <summary>Rapor; ilk açılışta güncel kurallar dönem kaydına kopyalanır.</summary>
    [HttpGet]
    public Task<DonemDegerlendirmeDto> Getir(Guid dersId, CancellationToken ct) => donem.GetirAsync(dersId, User.KullaniciId(), ct);

    /// <summary>Dönem Excel'i: Kurs Özeti, Öğrenci Puanları, Sınav İstatistikleri, Öğrenme Çıktıları.</summary>
    [HttpGet("excel")]
    public async Task<FileContentResult> Excel(Guid dersId, CancellationToken ct)
    {
        var rapor = await donem.ExcelAsync(dersId, User.KullaniciId(), ct);
        return File(rapor.Icerik, rapor.IcerikTuru, rapor.DosyaAdi);
    }

    [HttpPost("yeniden-hesapla")]
    public Task<DonemDegerlendirmeDto> YenidenHesapla(Guid dersId, CancellationToken ct) => donem.YenidenHesaplaAsync(dersId, User.KullaniciId(), ct);

    /// <summary>Tek ya da çok öğrencinin GANO'su; boş değer siler.</summary>
    [HttpPut("gano")]
    public Task<DonemDegerlendirmeDto> GanoYaz(Guid dersId, GanoIstegi istek, CancellationToken ct) =>
        donem.GanoYazAsync(dersId, User.KullaniciId(), istek, ct);

    /// <summary>Excel'den GANO (<c>OGRENCINO</c>, <c>GANO</c>); sütun bulunamazsa <c>degerSutunu</c> ile tekrar gönderilir.</summary>
    [HttpPost("gano/excel-yukle")]
    [RequestSizeLimit(IstekSiniri)]
    [RequestFormLimits(MultipartBodyLengthLimit = IstekSiniri)]
    public async Task<GanoYuklemeSonucuDto> GanoExcelYukle(Guid dersId, IFormFile? dosya, [FromForm] int? degerSutunu, CancellationToken ct)
    {
        if (dosya is not { Length: > 0 })
        {
            throw new IsKuraliHatasi("Dosya seçilmedi.");
        }

        await using var akis = dosya.OpenReadStream();
        return await donem.GanoExcelYukleAsync(dersId, User.KullaniciId(), akis, degerSutunu, ct);
    }
}
