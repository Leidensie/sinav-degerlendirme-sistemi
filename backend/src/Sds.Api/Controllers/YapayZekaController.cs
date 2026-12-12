using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.YapayZeka;
using Sds.Domain.Dersler;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers;

/// <summary>
/// Yapay zeka destekli işler (GEREKSINIMLER-v2 §8). Öneri uçları yalnız önizleme döner, hiçbir şeyi kaydetmez; her çağrı (başarısız
/// olsa da) model adıyla işlem kaydına yazılır. Kalıcı uçlar: onaylanan kitapçık metinleri ve sınavın değerlendirmesi.
/// </summary>
[ApiController]
public class YapayZekaController(IYapayZekaServisi servis, YapayZekaIslemServisi islemler) : ControllerBase
{
    private const string Sinav = "api/dersler/{dersId:guid}/sinavlar/{tur}";

    /// <summary>Arayüz yapay zeka düğmelerini buna göre etkinleştirir.</summary>
    [HttpGet("api/yapay-zeka/durum")]
    public YapayZekaDurumu Durum() => servis.Durum;

    /// <summary>(a) Soru kitapçığı (PDF/DOCX) → soru, şık, doğru cevap ve puan önizlemesi.</summary>
    [Islem(IslemTuru.YapayZeka, "Soru kitapçığı yapay zekayla okundu")]
    [HttpPost(Sinav + "/yapay-zeka/kitapcik")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    [RequestSizeLimit(YapayZekaIslemServisi.EnBuyukDosya + (1024 * 1024))]
    [RequestFormLimits(MultipartBodyLengthLimit = YapayZekaIslemServisi.EnBuyukDosya + (1024 * 1024))]
    public async Task<KitapcikOnizlemesiDto> KitapcikAyristir(Guid dersId, SinavTuru tur, IFormFile dosya, [FromForm] string kitapcik, CancellationToken ct)
    {
        await using var akis = dosya.OpenReadStream();
        return await islemler.KitapcikAyristirAsync(dersId, tur, kitapcik, dosya.FileName, akis, dosya.Length, ct);
    }

    [HttpGet(Sinav + "/kitapcik-metinleri")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<KitapcikMetinleriDto> KitapcikMetinleri(Guid dersId, SinavTuru tur, CancellationToken ct) => islemler.MetinleriGetirAsync(dersId, tur, ct);

    /// <summary>Önizlemede düzeltilen soru metinlerini onaylar (cevap anahtarı ayrıca kaydedilip onaylanır).</summary>
    [Islem(IslemTuru.CevapAnahtari, "Soru kitapçığı metinleri onaylandı")]
    [HttpPut(Sinav + "/kitapcik-metinleri")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<KitapcikMetinleriDto> KitapcikMetniKaydet(Guid dersId, SinavTuru tur, KitapcikMetniIstegi istek, CancellationToken ct) =>
        islemler.MetniKaydetAsync(dersId, tur, istek, ct);

    /// <summary>(b) Kitapçığın A'ya soru ve şık eşlemesi önerisi.</summary>
    [Islem(IslemTuru.YapayZeka, "Kitapçık soru ve şık eşleştirmesi önerildi")]
    [HttpPost(Sinav + "/yapay-zeka/kitapcik-esleme")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<IReadOnlyList<SoruEslemeOnerisi>> EslemeOner(Guid dersId, SinavTuru tur, [FromQuery] string kitapcik, CancellationToken ct) =>
        islemler.EslemeOnerAsync(dersId, tur, kitapcik, ct);

    /// <summary>(c) Soru–öğrenme çıktısı önerisi (ekrandaki çıktılarla).</summary>
    [Islem(IslemTuru.YapayZeka, "Soru–öğrenme çıktısı eşleştirmesi önerildi")]
    [HttpPost(Sinav + "/yapay-zeka/cikti-onerisi")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<IReadOnlyList<SoruCiktiOnerisi>> CiktiOner(Guid dersId, SinavTuru tur, CiktiOnerisiIstegi istek, CancellationToken ct) =>
        islemler.CiktiOnerAsync(dersId, tur, istek, ct);

    /// <summary>(d) Genel değerlendirme taslağı.</summary>
    [Islem(IslemTuru.YapayZeka, "Sınavın değerlendirme taslağı üretildi")]
    [HttpPost(Sinav + "/yapay-zeka/degerlendirme")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<DegerlendirmeDto> DegerlendirmeOner(Guid dersId, SinavTuru tur, CancellationToken ct) => islemler.DegerlendirmeOnerAsync(dersId, tur, ct);

    [Islem(IslemTuru.SinavGirisi, "Sınavın değerlendirmesi kaydedildi")]
    [HttpPut(Sinav + "/degerlendirme")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<DegerlendirmeDto> DegerlendirmeKaydet(Guid dersId, SinavTuru tur, DegerlendirmeIstegi istek, CancellationToken ct) =>
        islemler.DegerlendirmeKaydetAsync(dersId, tur, istek, ct);
}
