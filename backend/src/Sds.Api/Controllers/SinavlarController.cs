using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.Eslestirme;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Api.Controllers;

/// <summary>
/// Sınav kaydı ve çoktan seçmeli sihirbazın 1–3. adımları. Her ders + tür için tek sınav olduğundan sınav rotada türüyle anılır;
/// yetki rotadaki <c>{dersId}</c> üzerinden <see cref="DersErisimHandler"/>'da denetlenir.
/// </summary>
[ApiController]
[Route("api/dersler/{dersId:guid}/sinavlar")]
[Authorize(Policy = Politikalar.DersErisimi)]
public class SinavlarController(
    SinavServisi sinavlar,
    SinavDosyaServisi dosyalar,
    CevapAnahtariServisi anahtar,
    EslestirmeServisi eslestirme) : ControllerBase
{
    private const long IstekSiniri = SinavDosyasi.EnBuyukBoyut + 1024 * 1024;

    [HttpPost]
    public async Task<CreatedAtActionResult> Olustur(Guid dersId, SinavOlusturIstegi istek, CancellationToken ct)
    {
        var sinav = await sinavlar.OlusturAsync(dersId, User.KullaniciId(), istek, ct);
        return CreatedAtAction(nameof(Getir), new { dersId, tur = sinav.Tur }, sinav);
    }

    [HttpGet("{tur}")]
    public Task<SinavDto> Getir(Guid dersId, SinavTuru tur, CancellationToken ct) => sinavlar.GetirAsync(dersId, tur, ct);

    [HttpPut("{tur}/tarih")]
    public Task<SinavDto> TarihBelirle(Guid dersId, SinavTuru tur, SinavTarihiIstegi istek, CancellationToken ct) =>
        sinavlar.TarihBelirleAsync(dersId, tur, istek, ct);

    [HttpDelete("{tur}")]
    public async Task<NoContentResult> Sil(Guid dersId, SinavTuru tur, CancellationToken ct)
    {
        await sinavlar.SilAsync(dersId, tur, ct);
        return NoContent();
    }

    // ---- Adım 1: dosyalar ----

    [HttpGet("{tur}/dosyalar")]
    public Task<DosyalarDto> Dosyalar(Guid dersId, SinavTuru tur, CancellationToken ct) => dosyalar.GetirAsync(dersId, tur, ct);

    [HttpPost("{tur}/dosyalar/optik")]
    [RequestSizeLimit(IstekSiniri)]
    [RequestFormLimits(MultipartBodyLengthLimit = IstekSiniri)]
    public async Task<DosyalarDto> OptikYukle(Guid dersId, SinavTuru tur, IFormFile? dosya, CancellationToken ct)
    {
        var d = DosyaOlmali(dosya);
        await using var akis = d.OpenReadStream();
        return await dosyalar.OptikYukleAsync(dersId, tur, User.KullaniciId(), d.FileName, akis, ct);
    }

    [HttpDelete("{tur}/dosyalar/optik")]
    public Task<DosyalarDto> OptikSil(Guid dersId, SinavTuru tur, CancellationToken ct) => dosyalar.OptikSilAsync(dersId, tur, ct);

    [HttpPost("{tur}/dosyalar/sinif-listesi")]
    [RequestSizeLimit(IstekSiniri)]
    [RequestFormLimits(MultipartBodyLengthLimit = IstekSiniri)]
    public async Task<DosyalarDto> SinifListesiYukle(Guid dersId, SinavTuru tur, IFormFile? dosya, CancellationToken ct)
    {
        var d = DosyaOlmali(dosya);
        await using var akis = d.OpenReadStream();
        return await dosyalar.SinifListesiYukleAsync(dersId, tur, User.KullaniciId(), d.FileName, akis, ct);
    }

    [HttpDelete("{tur}/dosyalar/sinif-listesi/{sira:int}")]
    public Task<DosyalarDto> SinifListesiSil(Guid dersId, SinavTuru tur, int sira, CancellationToken ct) =>
        dosyalar.SinifListesiSilAsync(dersId, tur, sira, ct);

    [HttpPost("{tur}/dosyalar/sifirla")]
    public Task<DosyalarDto> DosyalariSifirla(Guid dersId, SinavTuru tur, CancellationToken ct) => dosyalar.SifirlaAsync(dersId, tur, ct);

    // ---- Adım 2: cevap anahtarı ----

    [HttpGet("{tur}/optik-satirlari")]
    public Task<IReadOnlyList<OptikSatiriDto>> OptikSatirlari(Guid dersId, SinavTuru tur, CancellationToken ct) =>
        anahtar.OptikSatirlariAsync(dersId, tur, ct);

    [HttpGet("{tur}/cevap-anahtari")]
    public Task<CevapAnahtariDto> CevapAnahtari(Guid dersId, SinavTuru tur, CancellationToken ct) => anahtar.GetirAsync(dersId, tur, ct);

    /// <summary>Taslak kaydı (eksik olabilir).</summary>
    [HttpPut("{tur}/cevap-anahtari")]
    public Task<CevapAnahtariDto> CevapAnahtariKaydet(Guid dersId, SinavTuru tur, CevapAnahtariIstegi istek, CancellationToken ct) =>
        anahtar.KaydetAsync(dersId, tur, istek, ct);

    [HttpPost("{tur}/cevap-anahtari/tamamla")]
    public Task<CevapAnahtariDto> CevapAnahtariTamamla(Guid dersId, SinavTuru tur, CancellationToken ct) => anahtar.TamamlaAsync(dersId, tur, ct);

    [HttpPost("{tur}/cevap-anahtari/sifirla")]
    public Task<CevapAnahtariDto> CevapAnahtariSifirla(Guid dersId, SinavTuru tur, CancellationToken ct) => anahtar.SifirlaAsync(dersId, tur, ct);

    // ---- Adım 3: eşleştirme ----

    [HttpGet("{tur}/eslestirme")]
    public Task<EslestirmeDto> Eslestirme(Guid dersId, SinavTuru tur, CancellationToken ct) => eslestirme.GetirAsync(dersId, tur, ct);

    [HttpPost("{tur}/eslestirme/eslestir")]
    public Task<EslestirmeDto> Eslestir(Guid dersId, SinavTuru tur, EslestirIstegi istek, CancellationToken ct) =>
        eslestirme.EslestirAsync(dersId, tur, istek, ct);

    [HttpPost("{tur}/eslestirme/coz")]
    public Task<EslestirmeDto> EslesmeyiCoz(Guid dersId, SinavTuru tur, EslesmeCozIstegi istek, CancellationToken ct) =>
        eslestirme.CozAsync(dersId, tur, istek, ct);

    [HttpPost("{tur}/eslestirme/goz-ardi")]
    public Task<EslestirmeDto> GozArdi(Guid dersId, SinavTuru tur, GozArdiIstegi istek, CancellationToken ct) =>
        eslestirme.GozArdiAsync(dersId, tur, istek, ct);

    [HttpPost("{tur}/eslestirme/kitapcik")]
    public Task<EslestirmeDto> KitapcikSec(Guid dersId, SinavTuru tur, KitapcikSecIstegi istek, CancellationToken ct) =>
        eslestirme.KitapcikSecAsync(dersId, tur, istek, ct);

    [HttpPost("{tur}/eslestirme/sifirla")]
    public Task<EslestirmeDto> EslestirmeyiSifirla(Guid dersId, SinavTuru tur, CancellationToken ct) => eslestirme.SifirlaAsync(dersId, tur, ct);

    [HttpPost("{tur}/eslestirme/tamamla")]
    public Task<EslestirmeDto> EslestirmeyiTamamla(Guid dersId, SinavTuru tur, CancellationToken ct) => eslestirme.TamamlaAsync(dersId, tur, ct);

    private static IFormFile DosyaOlmali(IFormFile? dosya) =>
        dosya is { Length: > 0 } ? dosya : throw new IsKuraliHatasi("Dosya seçilmedi.");
}
