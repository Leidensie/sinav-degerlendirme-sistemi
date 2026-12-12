using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.Sinavlar;
using Sds.Domain.Dersler;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers;

/// <summary>
/// Sihirbazın 5. adımı: kitapçık soru eşleştirmesi ve öğrenme çıktıları (GEREKSINIMLER §7.5, §7.6); sınavın tamamlanması ve
/// düzenlemeye açılması. Yetki rotadaki <c>{dersId}</c> üzerinden <see cref="DersErisimHandler"/>'da denetlenir.
/// </summary>
[ApiController]
[Route("api/dersler/{dersId:guid}/sinavlar/{tur}")]
[Authorize(Policy = Politikalar.DersErisimi)]
public class OgrenmeCiktilariController(OgrenmeCiktisiServisi servis) : ControllerBase
{
    [HttpGet("ogrenme-ciktilari")]
    public Task<OgrenmeCiktilariDto> Getir(Guid dersId, SinavTuru tur, CancellationToken ct) => servis.GetirAsync(dersId, tur, ct);

    /// <summary>Taslak olarak kaydeder; liste sırası çıktı sırasıdır. Kimliksiz çıktı yeni çıktıdır.</summary>
    [Islem(IslemTuru.OgrenmeCiktisi, "Öğrenme çıktıları ve soru eşleştirmesi kaydedildi")]
    [HttpPut("ogrenme-ciktilari")]
    public Task<OgrenmeCiktilariDto> Kaydet(Guid dersId, SinavTuru tur, CiktilarIstegi istek, CancellationToken ct) =>
        servis.CiktilariKaydetAsync(dersId, tur, User.KullaniciId(), istek, ct);

    /// <summary>"Kaydet ve Analizi Gör": sınav tamamlanır.</summary>
    [Islem(IslemTuru.AdimTamamlama, "Öğrenme çıktıları adımı tamamlandı, sınav tamamlandı")]
    [HttpPost("ogrenme-ciktilari/tamamla")]
    public Task<OgrenmeCiktilariDto> Tamamla(Guid dersId, SinavTuru tur, CancellationToken ct) => servis.TamamlaAsync(dersId, tur, ct);

    /// <summary>"Önceki sınavdan kopyala" için aynı ders kodunun diğer sınavları.</summary>
    [HttpGet("ogrenme-ciktilari/kopya-kaynaklari")]
    public Task<IReadOnlyList<KopyaKaynagiDto>> KopyaKaynaklari(Guid dersId, SinavTuru tur, CancellationToken ct) =>
        servis.KopyaKaynaklariAsync(dersId, tur, ct);

    [Islem(IslemTuru.OgrenmeCiktisi, "Kitapçık soru eşleştirmesi kaydedildi")]
    [HttpPut("kitapcik-eslemesi")]
    public Task<OgrenmeCiktilariDto> KitapcikEslemesi(Guid dersId, SinavTuru tur, KitapcikEslemesiIstegi istek, CancellationToken ct) =>
        servis.KitapcikEslemesiKaydetAsync(dersId, tur, istek, ct);

    [Islem(IslemTuru.OgrenmeCiktisi, "Kitapçık soru eşleştirmesi sıfırlandı")]
    [HttpPost("kitapcik-eslemesi/sifirla")]
    public Task<OgrenmeCiktilariDto> KitapcikEslemesiSifirla(Guid dersId, SinavTuru tur, CancellationToken ct) =>
        servis.KitapcikEslemesiSifirlaAsync(dersId, tur, ct);

    /// <summary>Tamamlanmış sınavı verileriyle taslağa döndürür.</summary>
    [Islem(IslemTuru.SinavGirisi, "Tamamlanmış sınav düzenlemeye açıldı")]
    [HttpPost("duzenlemeye-ac")]
    public Task<SinavDto> DuzenlemeyeAc(Guid dersId, SinavTuru tur, CancellationToken ct) => servis.DuzenlemeyeAcAsync(dersId, tur, ct);

    /// <summary>"Öğrenme Çıktılarını Getir": dersin (aynı kodun) önceden kullanılmış çıktıları.</summary>
    [HttpGet("~/api/dersler/{dersId:guid}/ogrenme-ciktilari")]
    public Task<IReadOnlyList<KaynakCiktisi>> Katalog(Guid dersId, CancellationToken ct) => servis.KatalogAsync(dersId, ct);
}
