using System.Globalization;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Dersler;

/// <summary>
/// Ders panosu ve ders sayfası. Derse erişim yetkisi burada değil, API'deki <c>DersErisimHandler</c>'da denetlenir
/// (<see cref="ErisebilirMiAsync"/> üzerinden).
/// </summary>
public class DersServisi(
    IDersDeposu dersler,
    IAkademikDonemDeposu donemler,
    IDersSinavSorgusu sinavlar,
    IKullaniciDeposu kullanicilar,
    IBirimIs birimIs,
    AkademikTakvimKurali takvim,
    TimeProvider saat)
{
    /// <summary>Takvim hesabı Türkiye saatine göre yapılır (UTC+3, yaz saati yok).</summary>
    private static readonly TimeSpan TurkiyeSaatFarki = TimeSpan.FromHours(3);

    private static readonly StringComparer TurkceSiralama = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), false);

    private static readonly SinavTuru[] SinavKartlari = [SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme];

    public async Task<AkademikYillarDto> AkademikYillarAsync(Guid kullaniciId, CancellationToken ct = default)
    {
        var (guncelYil, guncelDonem) = takvim.Guncel(DateOnly.FromDateTime(saat.GetUtcNow().ToOffset(TurkiyeSaatFarki).DateTime));
        var kayitli = (await dersler.EgitmeninYillariAsync(kullaniciId, ct)).Select(AkademikYil.Ayristir);
        var yillar = takvim.YilSecenekleri(guncelYil, kayitli).Select(y => y.ToString()).ToList();
        return new AkademikYillarDto(guncelYil.ToString(), guncelDonem, yillar);
    }

    public async Task<IReadOnlyList<DersOzetiDto>> ListeleAsync(Guid kullaniciId, string? yil, CancellationToken ct = default)
    {
        var akademikYil = AkademikYil.Ayristir(yil);
        var liste = await dersler.EgitmeninDersleriAsync(kullaniciId, akademikYil.ToString(), ct);
        return liste
            .OrderBy(d => d.AkademikDonem!.Donem)
            .ThenBy(d => d.Kod, StringComparer.Ordinal)
            .Select(Ozet)
            .ToList();
    }

    /// <summary>
    /// Yeni ders açar; oluşturan kişi eğitmen olur. Akademik dönem yoksa oluşturulur.
    /// Bir dönemde aynı kodla tek ders olur: dersi birden fazla eğitmen veriyorsa yönetici eğitmen ekler.
    /// </summary>
    public async Task<DersOzetiDto> OlusturAsync(Guid kullaniciId, DersOlusturIstegi istek, CancellationToken ct = default)
    {
        var yil = AkademikYil.Ayristir(istek.Yil);
        if (!Enum.IsDefined(istek.Donem))
        {
            throw new IsKuraliHatasi("Dönem geçersiz.");
        }

        var donem = await donemler.GetirAsync(yil.ToString(), istek.Donem, ct);
        if (donem is null)
        {
            donem = new AkademikDonem(yil, istek.Donem);
            donemler.Ekle(donem);
        }

        var ders = new Ders(
            istek.Kod ?? string.Empty, istek.Ad ?? string.Empty, donem.Id, istek.OgretimTuru, istek.Sinif, kullaniciId, saat.GetUtcNow());

        if (await dersler.KodVarMiAsync(donem.Id, ders.Kod, ct))
        {
            throw new IsKuraliHatasi(
                $"{yil} {DonemAdi(istek.Donem)} döneminde {ders.Kod} kodlu bir ders zaten var. "
                + "Bu dersi başka bir öğretim üyesiyle birlikte veriyorsanız sistem yöneticisinden eğitmen olarak eklenmenizi isteyin.");
        }

        dersler.Ekle(ders);
        await birimIs.KaydetAsync(ct);
        return Ozet(ders, donem);
    }

    public async Task<DersDetayDto> DetayAsync(Guid dersId, CancellationToken ct = default)
    {
        var ders = await GetirAsync(dersId, ct);
        var egitmenler = await kullanicilar.IdlerleGetirAsync(ders.Egitmenler.Select(e => e.KullaniciId).ToList(), ct);
        var girilen = await sinavlar.SinavlarAsync(dersId, ct);

        var kartlar = SinavKartlari.Select(t => girilen.FirstOrDefault(g => g.Tur == t) is { } g
            ? new SinavKartiDto(t, true, g.Format, g.Durum, g.TamamlananAdim)
            : new SinavKartiDto(t, false, null, null, null)).ToList();
        var donemAcik = DonemDegerlendirmeKurali.AcilabilirMi(girilen.Where(g => g.Durum == SinavDurumu.Tamamlandi).Select(g => g.Tur));

        var donem = ders.AkademikDonem!;
        return new DersDetayDto(
            ders.Id,
            ders.Kod,
            ders.Ad,
            donem.Yil,
            donem.Donem,
            ders.OgretimTuru,
            ders.Sinif,
            egitmenler.OrderBy(k => k.AdSoyad, TurkceSiralama)
                .Select(k => new EgitmenDto(k.Id, k.AdSoyad, k.Unvan))
                .ToList(),
            kartlar,
            donemAcik,
            donemAcik ? null : DonemDegerlendirmeKurali.KapaliAciklamasi,
            DersSilmeKurali.SilinebilirMi(girilen.Select(g => g.Tur)));
    }

    /// <summary>Ad, öğretim türü ve sınıfı günceller; kod ve akademik dönem değişmez.</summary>
    public async Task<DersOzetiDto> GuncelleAsync(Guid dersId, DersGuncelleIstegi istek, CancellationToken ct = default)
    {
        var ders = await GetirAsync(dersId, ct);
        ders.Guncelle(istek.Ad ?? string.Empty, istek.OgretimTuru, istek.Sinif);
        await birimIs.KaydetAsync(ct);
        return Ozet(ders);
    }

    /// <summary>Dersi eğitmen kayıtlarıyla birlikte siler; derste herhangi bir sınav kaydı varsa silinemez.</summary>
    public async Task SilAsync(Guid dersId, CancellationToken ct = default)
    {
        var ders = await GetirAsync(dersId, ct);
        DersSilmeKurali.Denetle((await sinavlar.SinavlarAsync(dersId, ct)).Select(g => g.Tur));
        dersler.Sil(ders);
        await birimIs.KaydetAsync(ct);
    }

    public Task<bool> ErisebilirMiAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default) =>
        dersler.EgitmenMiAsync(dersId, kullaniciId, ct);

    private async Task<Ders> GetirAsync(Guid dersId, CancellationToken ct) =>
        await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");

    public static string DonemAdi(Donem donem) => donem switch
    {
        Donem.Guz => "Güz",
        Donem.Bahar => "Bahar",
        _ => donem.ToString(),
    };

    private static DersOzetiDto Ozet(Ders d) => Ozet(d, d.AkademikDonem!);

    private static DersOzetiDto Ozet(Ders d, AkademikDonem donem) =>
        new(d.Id, d.Kod, d.Ad, donem.Yil, donem.Donem, d.OgretimTuru, d.Sinif);
}
