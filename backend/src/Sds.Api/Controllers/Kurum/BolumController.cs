using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.Auth;
using Sds.Application.DersAktarimi;
using Sds.Application.Dersler;
using Sds.Application.Kurum;
using Sds.Application.Ortak;
using Sds.Domain.Kullanicilar;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers.Kurum;

/// <summary>
/// Bölüm başkanının ekranları (GEREKSINIMLER-v2 §1, §2): yalnız kendi bölümü (<see cref="BolumErisimHandler"/>); bölüm içindeki
/// kullanıcının ya da dersin o bölüme ait olduğu serviste denetlenir (değilse 403).
/// </summary>
[ApiController]
[Route("api/bolumler/{bolumId:guid}")]
[Authorize(Policy = Politikalar.BolumBaskani)]
public class BolumController(
    BolumServisi bolum,
    DersServisi dersler,
    SifreTalepServisi talepler,
    DersAktarimServisi aktarim,
    IDersVeriSablonu sablon,
    IKaynakOkumaIsleri okumalar) : ControllerBase
{
    /// <summary>En büyük ders verisi dosyası (Excel).</summary>
    public const long AktarimEnBuyukDosya = 10 * 1024 * 1024;
    [HttpGet]
    public Task<BolumOzetiDto> Ozet(Guid bolumId, CancellationToken ct) => bolum.OzetAsync(bolumId, ct);

    [HttpGet("kullanicilar")]
    public Task<IReadOnlyList<BolumKullanicisiDto>> Kullanicilar(Guid bolumId, CancellationToken ct) => bolum.KullanicilarAsync(bolumId, ct);

    /// <summary>Öğretim elemanı ya da yardımcı hesabı açar; rastgele geçici şifre yalnız bu yanıtta döner.</summary>
    [Islem(IslemTuru.KullaniciIslemi, "Kullanıcı hesabı açıldı")]
    [HttpPost("kullanicilar")]
    public Task<BolumKullaniciEklendiDto> KullaniciEkle(Guid bolumId, BolumKullaniciEkleIstegi istek, CancellationToken ct) =>
        bolum.KullaniciEkleAsync(bolumId, istek, ct);

    [Islem(IslemTuru.RolAtama, "Kullanıcının rolleri değiştirildi")]
    [HttpPut("kullanicilar/{id:guid}/roller")]
    public Task<BolumKullanicisiDto> Roller(Guid bolumId, Guid id, BolumRolIstegi istek, CancellationToken ct) =>
        bolum.RolleriDegistirAsync(bolumId, id, istek, ct);

    [Islem(IslemTuru.KullaniciIslemi, "Kullanıcı pasifleştirildi")]
    [HttpPost("kullanicilar/{id:guid}/pasiflestir")]
    public Task<BolumKullanicisiDto> Pasiflestir(Guid bolumId, Guid id, CancellationToken ct) =>
        bolum.AktiflikAsync(bolumId, id, false, User.KullaniciId(), ct);

    [Islem(IslemTuru.KullaniciIslemi, "Kullanıcı aktifleştirildi")]
    [HttpPost("kullanicilar/{id:guid}/aktiflestir")]
    public Task<BolumKullanicisiDto> Aktiflestir(Guid bolumId, Guid id, CancellationToken ct) =>
        bolum.AktiflikAsync(bolumId, id, true, User.KullaniciId(), ct);

    [Islem(IslemTuru.SifreSifirlama, "Kullanıcının şifresi sıfırlandı")]
    [HttpPost("kullanicilar/{id:guid}/sifre-sifirla")]
    public Task<GeciciSifreDto> SifreSifirla(Guid bolumId, Guid id, CancellationToken ct) =>
        bolum.SifreSifirlaAsync(bolumId, id, User.KullaniciId(), ct);

    [HttpGet("dersler")]
    public Task<BolumDersleriDto> Dersler(Guid bolumId, [FromQuery] string? yil, CancellationToken ct) => bolum.DerslerAsync(bolumId, yil, ct);

    [Islem(IslemTuru.DersIslemi, "Ders eklendi")]
    [HttpPost("dersler")]
    public async Task<ActionResult<DersOzetiDto>> DersEkle(Guid bolumId, DersOlusturIstegi istek, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await dersler.OlusturAsync(bolumId, User.KullaniciId(), istek, ct));

    /// <summary>Ad, öğretim türü ve sınıf; kod ve dönem değişmez.</summary>
    [Islem(IslemTuru.DersIslemi, "Ders bilgileri güncellendi")]
    [HttpPut("dersler/{dersId:guid}")]
    public Task<DersOzetiDto> DersGuncelle(Guid bolumId, Guid dersId, DersGuncelleIstegi istek, CancellationToken ct) =>
        dersler.GuncelleAsync(bolumId, dersId, istek, ct);

    /// <summary>Yalnızca derste hiç sınav kaydı yoksa.</summary>
    [Islem(IslemTuru.DersIslemi, "Ders silindi")]
    [HttpDelete("dersler/{dersId:guid}")]
    public async Task<NoContentResult> DersSil(Guid bolumId, Guid dersId, CancellationToken ct)
    {
        await dersler.SilAsync(bolumId, dersId, ct);
        return NoContent();
    }

    [Islem(IslemTuru.EgitmenAtama, "Derse eğitmen atandı")]
    [HttpPost("dersler/{dersId:guid}/egitmenler")]
    public Task<BolumDersiDto> EgitmenEkle(Guid bolumId, Guid dersId, EgitmenIstegi istek, CancellationToken ct) =>
        bolum.EgitmenEkleAsync(bolumId, dersId, istek.KullaniciId, ct);

    [Islem(IslemTuru.EgitmenAtama, "Eğitmen dersten çıkarıldı")]
    [HttpDelete("dersler/{dersId:guid}/egitmenler/{kullaniciId:guid}")]
    public Task<BolumDersiDto> EgitmenCikar(Guid bolumId, Guid dersId, Guid kullaniciId, CancellationToken ct) =>
        bolum.EgitmenCikarAsync(bolumId, dersId, kullaniciId, ct);

    /// <summary>Ders verisi aktarım şablonu (boş Excel: sayfalar, başlıklar, açıklama).</summary>
    [HttpGet("ders-aktarimi/sablon")]
    public FileContentResult AktarimSablonu()
    {
        var dosya = sablon.Sablon();
        return File(dosya.Icerik, dosya.IcerikTuru, dosya.DosyaAdi);
    }

    /// <summary>Kaynağı okur ve sistemle karşılaştırır; hiçbir şeyi değiştirmez.</summary>
    [IslemKaydiYok("Yalnız önizleme, veri değiştirmez (dosya POST ile gelir). Uygulama ayrıca kaydedilir.")]
    [HttpPost("ders-aktarimi/onizleme")]
    [RequestSizeLimit(AktarimEnBuyukDosya + (1024 * 1024))]
    [RequestFormLimits(MultipartBodyLengthLimit = AktarimEnBuyukDosya + (1024 * 1024))]
    public async Task<AktarimOnizlemesiDto> AktarimOnizle(Guid bolumId, IFormFile dosya, [FromForm] string? yil, CancellationToken ct)
    {
        DosyaBoyutu(dosya);
        await using var akis = dosya.OpenReadStream();
        return await aktarim.OnizleAsync(bolumId, yil, akis, dosya.FileName, ct);
    }

    /// <summary>
    /// Önizlenen değişiklikleri uygular (aynı dosya ve önizlemenin parmak izi). Açılan hesapların geçici şifreleri yalnız bu yanıttaki
    /// Excel'dedir.
    /// </summary>
    [Islem(IslemTuru.DersAktarimi, "Ders verisi aktarıldı")]
    [HttpPost("ders-aktarimi/uygula")]
    [RequestSizeLimit(AktarimEnBuyukDosya + (1024 * 1024))]
    [RequestFormLimits(MultipartBodyLengthLimit = AktarimEnBuyukDosya + (1024 * 1024))]
    public async Task<AktarimSonucuDto> AktarimUygula(
        Guid bolumId, IFormFile dosya, [FromForm] string? yil, [FromForm] string? parmakIzi, CancellationToken ct)
    {
        DosyaBoyutu(dosya);
        await using var akis = dosya.OpenReadStream();
        return await aktarim.UygulaAsync(bolumId, yil, akis, dosya.FileName, parmakIzi, User.KullaniciId(), ct);
    }

    /// <summary>
    /// Bologna sitesinden okumayı arka planda başlatır (siteye aynı anda en fazla 3 istek). Durum ve önizleme
    /// <c>GET ders-aktarimi/bologna/{isId}</c> ile izlenir. Bölümde süren bir okuma varsa yenisi başlamaz, o döner.
    /// </summary>
    [IslemKaydiYok("Yalnız Bologna sitesinden okuma başlatır, sistemde veri değiştirmez. Uygulama ayrıca kaydedilir.")]
    [HttpPost("ders-aktarimi/bologna")]
    public async Task<KaynakOkumaDurumu> BolognaOkumaBaslat(Guid bolumId, BolognaOkumaIstegi istek, CancellationToken ct)
    {
        var kaynak = aktarim.Kaynak(DersVeriKaynaklari.BolognaWeb);
        var okuma = await aktarim.BolognaIstegiAsync(bolumId, istek.SecmeliDersler, ct);
        return okumalar.Baslat(bolumId, kaynak, okuma, kaynak.Ad);
    }

    /// <summary>Okumanın ilerlemesi ("x / y ders kontrol edildi"); bittiyse seçili yıl için önizleme (sistemle karşılaştırma).</summary>
    [HttpGet("ders-aktarimi/bologna/{isId:guid}")]
    public async Task<BolognaOkumaYaniti> BolognaOkumaDurumu(Guid bolumId, Guid isId, [FromQuery] string? yil, CancellationToken ct)
    {
        var durum = okumalar.Durum(isId, bolumId) ?? throw new BulunamadiHatasi(BolognaOkumasiYok);
        var sonuc = okumalar.Sonuc(isId, bolumId);
        return new BolognaOkumaYaniti(
            durum, sonuc is null ? null : await aktarim.OnizleAsync(bolumId, yil, sonuc.Veri, sonuc.KaynakAdi, sonuc.Etiket, ct));
    }

    /// <summary>"Eksik e-postaları Excel ile tamamla": okunan dersler, çıktılar ve hocalar; bilinmeyen e-postalar boş.</summary>
    [HttpGet("ders-aktarimi/bologna/{isId:guid}/eksik-eposta-sablonu")]
    public async Task<FileContentResult> BolognaEksikEpostaSablonu(Guid bolumId, Guid isId, CancellationToken ct)
    {
        var sonuc = okumalar.Sonuc(isId, bolumId) ?? throw new BulunamadiHatasi(BolognaOkumasiYok);
        var dosya = await aktarim.EksikEpostaSablonuAsync(bolumId, sonuc.Veri, ct);
        return File(dosya.Icerik, dosya.IcerikTuru, dosya.DosyaAdi);
    }

    /// <summary>Bologna'dan okunan veriyi uygular (önizlemenin parmak izi ile). Eşleşmeyen hocalara hesap açılmaz.</summary>
    [Islem(IslemTuru.DersAktarimi, "Ders verisi Bologna sitesinden aktarıldı")]
    [HttpPost("ders-aktarimi/bologna/{isId:guid}/uygula")]
    public async Task<AktarimSonucuDto> BolognaUygula(Guid bolumId, Guid isId, BolognaUygulaIstegi istek, CancellationToken ct)
    {
        var sonuc = okumalar.Sonuc(isId, bolumId) ?? throw new BulunamadiHatasi(BolognaOkumasiYok);
        return await aktarim.UygulaAsync(bolumId, istek.Yil, sonuc.Veri, sonuc.KaynakAdi, sonuc.Etiket, istek.ParmakIzi, User.KullaniciId(), ct);
    }

    private const string BolognaOkumasiYok = "Bologna okuması bulunamadı ya da süresi doldu (30 dakika). Bologna'dan yeniden okuyun.";

    private static void DosyaBoyutu(IFormFile dosya)
    {
        if (dosya.Length == 0 || dosya.Length > AktarimEnBuyukDosya)
        {
            throw new Domain.IsKuraliHatasi($"Dosya boş ya da çok büyük (en fazla {AktarimEnBuyukDosya / 1024 / 1024} MB).");
        }
    }

    /// <summary>Bölümdeki öğretim elemanı ve yardımcıların şifre sıfırlama talepleri.</summary>
    [HttpGet("sifre-talepleri")]
    public Task<IReadOnlyList<SifreTalebiDto>> SifreTalepleri(Guid bolumId, [FromQuery] TalepDurumu durum, CancellationToken ct) =>
        talepler.ListeleAsync(TalepKapsami.Bolum(bolumId, User.KullaniciId()), durum, ct);

    [Islem(IslemTuru.SifreSifirlama, "Şifre talebi onaylandı, geçici şifre üretildi")]
    [HttpPost("sifre-talepleri/{id:guid}/onayla")]
    public Task<SifreTalebiOnayDto> TalepOnayla(Guid bolumId, Guid id, CancellationToken ct) =>
        talepler.OnaylaAsync(TalepKapsami.Bolum(bolumId, User.KullaniciId()), id, ct);

    [Islem(IslemTuru.SifreTalebi, "Şifre talebi reddedildi")]
    [HttpPost("sifre-talepleri/{id:guid}/reddet")]
    public Task<SifreTalebiDto> TalepReddet(Guid bolumId, Guid id, CancellationToken ct) =>
        talepler.ReddetAsync(TalepKapsami.Bolum(bolumId, User.KullaniciId()), id, ct);
}

public record BolognaOkumaIstegi(bool SecmeliDersler);

public record BolognaUygulaIstegi(string? Yil, string? ParmakIzi);

/// <param name="Onizleme">Okuma bittiyse seçili yılın önizlemesi; sürüyorsa ya da hata varsa boş.</param>
public record BolognaOkumaYaniti(KaynakOkumaDurumu Durum, AktarimOnizlemesiDto? Onizleme);
