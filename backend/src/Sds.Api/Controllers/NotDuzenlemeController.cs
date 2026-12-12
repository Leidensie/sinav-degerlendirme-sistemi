using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.Puanlama;
using Sds.Application.Raporlama;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers;

/// <summary>
/// Sihirbazın 4. adımı: not düzenleme (GEREKSINIMLER §7.4). Çoktan seçmeli ve açık uçlu sınavda aynı uçlar kullanılır;
/// yetki rotadaki <c>{dersId}</c> üzerinden <see cref="DersErisimHandler"/>'da denetlenir.
/// </summary>
[ApiController]
[Route("api/dersler/{dersId:guid}/sinavlar/{tur}/not-duzenleme")]
[Authorize(Policy = Politikalar.DersErisimi)]
public class NotDuzenlemeController(NotDuzenlemeServisi notlar) : ControllerBase
{
    private const long IstekSiniri = SinavDosyasi.EnBuyukBoyut + 1024 * 1024;

    [HttpGet]
    public Task<NotDuzenlemeDto> Getir(Guid dersId, SinavTuru tur, CancellationToken ct) => notlar.GetirAsync(dersId, tur, ct);

    [Islem(IslemTuru.EkNot, "Ek not kalemi eklendi")]
    [HttpPost("kalemler")]
    public Task<NotDuzenlemeDto> KalemEkle(Guid dersId, SinavTuru tur, KalemIstegi istek, CancellationToken ct) =>
        notlar.KalemEkleAsync(dersId, tur, User.KullaniciId(), istek, ct);

    [Islem(IslemTuru.EkNot, "Ek not kalemi güncellendi")]
    [HttpPut("kalemler/{kalemId:guid}")]
    public Task<NotDuzenlemeDto> KalemGuncelle(Guid dersId, SinavTuru tur, Guid kalemId, KalemIstegi istek, CancellationToken ct) =>
        notlar.KalemGuncelleAsync(dersId, tur, kalemId, istek, ct);

    [Islem(IslemTuru.EkNot, "Ek not kalemi silindi")]
    [HttpDelete("kalemler/{kalemId:guid}")]
    public Task<NotDuzenlemeDto> KalemSil(Guid dersId, SinavTuru tur, Guid kalemId, CancellationToken ct) =>
        notlar.KalemSilAsync(dersId, tur, kalemId, ct);

    /// <summary>Tek değer ya da seçili öğrencilere toplu değer; boş değer siler.</summary>
    [Islem(IslemTuru.EkNot, "Ek not değerleri yazıldı")]
    [HttpPut("kalemler/{kalemId:guid}/degerler")]
    public Task<NotDuzenlemeDto> DegerleriYaz(Guid dersId, SinavTuru tur, Guid kalemId, DegerlerIstegi istek, CancellationToken ct) =>
        notlar.DegerleriYazAsync(dersId, tur, kalemId, User.KullaniciId(), istek, ct);

    /// <summary>Excel'den ek not: dosya + hedef kalem (mevcut <c>kalemId</c> ya da yeni kalemin adı, türü, ağırlığı).</summary>
    [Islem(IslemTuru.EkNot, "Ek not değerleri Excel'den yüklendi")]
    [HttpPost("excel-yukle")]
    [RequestSizeLimit(IstekSiniri)]
    [RequestFormLimits(MultipartBodyLengthLimit = IstekSiniri)]
    public async Task<EkNotYuklemeSonucuDto> ExcelYukle(
        Guid dersId, SinavTuru tur, IFormFile? dosya, [FromForm] EkNotYuklemeIstegi istek, CancellationToken ct)
    {
        if (dosya is not { Length: > 0 })
        {
            throw new IsKuraliHatasi("Dosya seçilmedi.");
        }

        await using var akis = dosya.OpenReadStream();
        return await notlar.ExcelYukleAsync(dersId, tur, User.KullaniciId(), istek, akis, ct);
    }

    [HttpGet("sablon")]
    public async Task<FileContentResult> Sablon(Guid dersId, SinavTuru tur, CancellationToken ct) =>
        Dosya(await notlar.SablonAsync(dersId, tur, ct));

    [Islem(IslemTuru.NotDegisikligi, "Puan elle düzeltildi")]
    [HttpPost("elle-duzeltme")]
    public Task<NotDuzenlemeDto> ElleDuzelt(Guid dersId, SinavTuru tur, ElleDuzeltIstegi istek, CancellationToken ct) =>
        notlar.ElleDuzeltAsync(dersId, tur, User.KullaniciId(), istek, ct);

    [HttpGet("gecmis/{ogrenciNo}")]
    public Task<IReadOnlyList<ElleDuzeltmeDto>> Gecmis(Guid dersId, SinavTuru tur, string ogrenciNo, CancellationToken ct) =>
        notlar.GecmisAsync(dersId, tur, ogrenciNo, ct);

    [Islem(IslemTuru.NotDegisikligi, "Not düzenleme adımı sıfırlandı")]
    [HttpPost("sifirla")]
    public Task<NotDuzenlemeDto> Sifirla(Guid dersId, SinavTuru tur, CancellationToken ct) => notlar.SifirlaAsync(dersId, tur, User.KullaniciId(), ct);

    [Islem(IslemTuru.AdimTamamlama, "Not düzenleme adımı tamamlandı")]
    [HttpPost("tamamla")]
    public Task<NotDuzenlemeDto> Tamamla(Guid dersId, SinavTuru tur, CancellationToken ct) => notlar.TamamlaAsync(dersId, tur, ct);

    [HttpGet("excel")]
    public async Task<FileContentResult> Excel(Guid dersId, SinavTuru tur, CancellationToken ct) => Dosya(await notlar.ExcelAsync(dersId, tur, ct));

    private FileContentResult Dosya(RaporDosyasi rapor) => File(rapor.Icerik, rapor.IcerikTuru, rapor.DosyaAdi);
}
