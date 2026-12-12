using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.Analiz;
using Sds.Application.Raporlama;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers;

/// <summary>
/// Açık uçlu sihirbazın 2. (Soru Sayısı) ve 3. (Not Yükleme) adımları ve açık uçlu analiz (GEREKSINIMLER §8, §9.2). 1. adım
/// (sınıf listesi) ve 4–5. adımlar çoktan seçmeliyle ortak uçlardır. Yetki rotadaki <c>{dersId}</c> üzerinden denetlenir.
/// </summary>
[ApiController]
[Route("api/dersler/{dersId:guid}/sinavlar/{tur}/acik-uclu")]
[Authorize(Policy = Politikalar.DersErisimi)]
public class AcikUcluController(AcikUcluServisi acikUclu, SinavAnalizServisi analiz) : ControllerBase
{
    private const long IstekSiniri = SinavDosyasi.EnBuyukBoyut + 1024 * 1024;

    [HttpGet("soru-yapisi")]
    public Task<SoruYapisiDto> Yapi(Guid dersId, SinavTuru tur, CancellationToken ct) => acikUclu.YapiGetirAsync(dersId, tur, ct);

    [Islem(IslemTuru.SinavGirisi, "Soru sayısı ve puanları kaydedildi")]
    [HttpPut("soru-yapisi")]
    public Task<SoruYapisiDto> YapiKaydet(Guid dersId, SinavTuru tur, SoruYapisiIstegi istek, CancellationToken ct) =>
        acikUclu.YapiKaydetAsync(dersId, tur, istek, ct);

    [HttpGet("puanlar")]
    public Task<NotYuklemeDto> Puanlar(Guid dersId, SinavTuru tur, CancellationToken ct) => acikUclu.TabloGetirAsync(dersId, tur, ct);

    /// <summary>Puan dosyası ya da doldurulmuş şablon; puan sütunu bulunamazsa <c>degerSutunu</c> ile yeniden gönderilir.</summary>
    [Islem(IslemTuru.NotDegisikligi, "Puanlar dosyadan yüklendi")]
    [HttpPost("puanlar/yukle")]
    [RequestSizeLimit(IstekSiniri)]
    [RequestFormLimits(MultipartBodyLengthLimit = IstekSiniri)]
    public async Task<PuanYuklemeSonucuDto> Yukle(Guid dersId, SinavTuru tur, IFormFile? dosya, [FromForm] int? degerSutunu, CancellationToken ct)
    {
        if (dosya is not { Length: > 0 })
        {
            throw new IsKuraliHatasi("Dosya seçilmedi.");
        }

        await using var akis = dosya.OpenReadStream();
        return await acikUclu.YukleAsync(dersId, tur, User.KullaniciId(), degerSutunu, akis, ct);
    }

    [Islem(IslemTuru.NotDegisikligi, "Puanlar elle girildi")]
    [HttpPut("puanlar/elle")]
    public Task<NotYuklemeDto> Elle(Guid dersId, SinavTuru tur, ElleNotIstegi istek, CancellationToken ct) =>
        acikUclu.ElleYazAsync(dersId, tur, User.KullaniciId(), istek, ct);

    [Islem(IslemTuru.AdimTamamlama, "Not yükleme adımı tamamlandı")]
    [HttpPost("puanlar/tamamla")]
    public Task<NotYuklemeDto> Tamamla(Guid dersId, SinavTuru tur, CancellationToken ct) => acikUclu.TamamlaAsync(dersId, tur, ct);

    [Islem(IslemTuru.NotDegisikligi, "Puanlar sıfırlandı")]
    [HttpPost("puanlar/sifirla")]
    public Task<NotYuklemeDto> Sifirla(Guid dersId, SinavTuru tur, CancellationToken ct) => acikUclu.SifirlaAsync(dersId, tur, ct);

    [HttpGet("puanlar/sablon")]
    public async Task<FileContentResult> Sablon(Guid dersId, SinavTuru tur, CancellationToken ct) => Dosya(await acikUclu.SablonAsync(dersId, tur, ct));

    [HttpGet("analiz")]
    public Task<AcikUcluAnaliziDto> Analiz(Guid dersId, SinavTuru tur, CancellationToken ct) => analiz.AcikUcluGetirAsync(dersId, tur, ct);

    [HttpGet("analiz/excel")]
    public async Task<FileContentResult> AnalizExcel(Guid dersId, SinavTuru tur, CancellationToken ct) =>
        Dosya(await analiz.AcikUcluExcelAsync(dersId, tur, ct));

    private FileContentResult Dosya(RaporDosyasi r) => File(r.Icerik, r.IcerikTuru, r.DosyaAdi);
}
