using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.DonemDegerlendirme;
using Sds.Domain;
using Sds.Domain.Sinavlar;
using Sds.Domain.IslemKayitlari;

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

    [Islem(IslemTuru.SinavGirisi, "Dönem değerlendirmesi güncel kurallarla yeniden hesaplandı")]
    [HttpPost("yeniden-hesapla")]
    public Task<DonemDegerlendirmeDto> YenidenHesapla(Guid dersId, CancellationToken ct) => donem.YenidenHesaplaAsync(dersId, User.KullaniciId(), ct);
}
