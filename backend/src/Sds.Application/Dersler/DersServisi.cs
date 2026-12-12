using System.Globalization;
using Sds.Application.Kullanicilar;
using Sds.Application.Kurum;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Dersler;

/// <summary>
/// Ders panosu, ders sayfası, ders açma/düzenleme/silme ve yardımcı ataması. Derse erişim yetkisi burada değil, API'deki
/// <c>DersErisimHandler</c>'da denetlenir (<see cref="ErisimAsync"/> üzerinden). Ders açma, düzenleme ve silme bölüm başkanınındır
/// (bölüm kapsamı <c>BolumErisimHandler</c>'da, dersin o bölüme ait olduğu burada denetlenir).
/// </summary>
public class DersServisi(
    IDersDeposu dersler,
    IAkademikDonemDeposu donemler,
    IDersSinavSorgusu sinavlar,
    IKullaniciDeposu kullanicilar,
    IKurumDeposu kurum,
    IBirimIs birimIs,
    AkademikTakvimKurali takvim,
    TimeProvider saat)
{
    /// <summary>Takvim hesabı Türkiye saatine göre yapılır (UTC+3, yaz saati yok).</summary>
    private static readonly TimeSpan TurkiyeSaatFarki = TimeSpan.FromHours(3);

    private static readonly StringComparer TurkceSiralama = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), false);

    private static readonly SinavTuru[] SinavKartlari = [SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme];

    public (AkademikYil Yil, Donem Donem) Guncel() =>
        takvim.Guncel(DateOnly.FromDateTime(saat.GetUtcNow().ToOffset(TurkiyeSaatFarki).DateTime));

    public async Task<AkademikYillarDto> AkademikYillarAsync(Guid kullaniciId, CancellationToken ct = default)
    {
        var (guncelYil, guncelDonem) = Guncel();
        var kayitli = (await dersler.KullanicininYillariAsync(kullaniciId, ct)).Select(AkademikYil.Ayristir);
        var yillar = takvim.YilSecenekleri(guncelYil, kayitli).Select(y => y.ToString()).ToList();
        return new AkademikYillarDto(guncelYil.ToString(), guncelDonem, yillar);
    }

    /// <summary>Ders panosu: kullanıcının eğitmen ya da yardımcı olduğu dersler.</summary>
    public async Task<IReadOnlyList<DersOzetiDto>> ListeleAsync(Guid kullaniciId, string? yil, CancellationToken ct = default)
    {
        var akademikYil = AkademikYil.Ayristir(yil);
        var liste = await dersler.KullanicininDersleriAsync(kullaniciId, akademikYil.ToString(), ct);
        return liste
            .OrderBy(d => d.AkademikDonem!.Donem)
            .ThenBy(d => d.Kod, StringComparer.Ordinal)
            .Select(d => Ozet(d) with { Rol = d.EgitmenMi(kullaniciId) ? DersteRol.Egitmen : DersteRol.Yardimci })
            .ToList();
    }

    /// <summary>
    /// Bölüm başkanı yeni ders açar. Akademik dönemi Dekanlık açmış olmalı ve dönem açık olmalıdır. Bir dönemde aynı kodla tek ders
    /// olur. Eğitmen verilirse bölümün aktif öğretim elemanı olmalıdır.
    /// </summary>
    public async Task<DersOzetiDto> OlusturAsync(Guid bolumId, Guid olusturanId, DersOlusturIstegi istek, CancellationToken ct = default)
    {
        var yil = AkademikYil.Ayristir(istek.Yil);
        if (!Enum.IsDefined(istek.Donem))
        {
            throw new IsKuraliHatasi("Dönem geçersiz.");
        }

        var donem = await donemler.GetirAsync(yil.ToString(), istek.Donem, ct)
            ?? throw new IsKuraliHatasi($"{yil} {DonemAdi(istek.Donem)} dönemi henüz açılmamış. Dönemi Dekanlık açar.");
        donem.DersEklenebilirMi();

        if (istek.EgitmenId is { } egitmenId)
        {
            await BolumunOgretimElemaniAsync(bolumId, egitmenId, ct);
        }

        var ders = new Ders(
            istek.Kod ?? string.Empty,
            istek.Ad ?? string.Empty,
            bolumId,
            donem.Id,
            istek.OgretimTuru,
            istek.Sinif,
            olusturanId,
            saat.GetUtcNow(),
            istek.EgitmenId);

        if (await dersler.KodVarMiAsync(donem.Id, ders.Kod, ct))
        {
            throw new IsKuraliHatasi($"{yil} {DonemAdi(istek.Donem)} döneminde {ders.Kod} kodlu bir ders zaten var.");
        }

        dersler.Ekle(ders);
        await birimIs.KaydetAsync(ct);
        return Ozet(ders, donem);
    }

    public async Task<DersDetayDto> DetayAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var ders = await GetirAsync(dersId, ct);
        var kisiler = (await kullanicilar.IdlerleGetirAsync(
                ders.Egitmenler.Select(e => e.KullaniciId).Concat(ders.Yardimcilar.Select(y => y.KullaniciId)).ToList(), ct))
            .ToDictionary(k => k.Id);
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
            Kisiler(ders.Egitmenler.Select(e => e.KullaniciId), kisiler),
            kartlar,
            donemAcik,
            donemAcik ? null : DonemDegerlendirmeKurali.KapaliAciklamasi,
            DersSilmeKurali.SilinebilirMi(girilen.Select(g => g.Tur)),
            ders.EgitmenMi(kullaniciId) ? DersteRol.Egitmen : ders.YardimciMi(kullaniciId) ? DersteRol.Yardimci : DersteRol.Okuyucu,
            Kisiler(ders.Yardimcilar.Select(y => y.KullaniciId), kisiler),
            donem.Durum,
            (await kurum.BolumAsync(ders.BolumId, ct))?.Ad);
    }

    /// <summary>Ad, öğretim türü ve sınıfı günceller (bölüm başkanı); kod ve akademik dönem değişmez.</summary>
    public async Task<DersOzetiDto> GuncelleAsync(Guid bolumId, Guid dersId, DersGuncelleIstegi istek, CancellationToken ct = default)
    {
        var ders = await BolumunDersiAsync(bolumId, dersId, ct);
        ders.Guncelle(istek.Ad ?? string.Empty, istek.OgretimTuru, istek.Sinif);
        await birimIs.KaydetAsync(ct);
        return Ozet(ders);
    }

    /// <summary>Dersi eğitmen ve yardımcı kayıtlarıyla birlikte siler (bölüm başkanı); derste herhangi bir sınav kaydı varsa silinemez.</summary>
    public async Task SilAsync(Guid bolumId, Guid dersId, CancellationToken ct = default)
    {
        var ders = await BolumunDersiAsync(bolumId, dersId, ct);
        DersSilmeKurali.Denetle((await sinavlar.SinavlarAsync(dersId, ct)).Select(g => g.Tur));
        dersler.Sil(ders);
        await birimIs.KaydetAsync(ct);
    }

    /// <summary>Bölüm başkanı dersin eğitmenini atar: bölümün aktif öğretim elemanı olmalıdır.</summary>
    public async Task<Ders> EgitmenEkleAsync(Guid bolumId, Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var ders = await BolumunDersiAsync(bolumId, dersId, ct);
        var k = await BolumunOgretimElemaniAsync(bolumId, kullaniciId, ct);
        if (ders.EgitmenMi(kullaniciId))
        {
            throw new IsKuraliHatasi($"{k.AdSoyad} zaten bu dersin eğitmeni.");
        }

        if (ders.YardimciMi(kullaniciId))
        {
            ders.YardimciCikar(kullaniciId);
        }

        ders.EgitmenEkle(kullaniciId);
        await birimIs.KaydetAsync(ct);
        return ders;
    }

    public async Task<Ders> EgitmenCikarAsync(Guid bolumId, Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var ders = await BolumunDersiAsync(bolumId, dersId, ct);
        ders.EgitmenCikar(kullaniciId);
        await birimIs.KaydetAsync(ct);
        return ders;
    }

    /// <summary>Dersin eğitmeninin atayabileceği yardımcılar: dersin bölümündeki aktif, yardımcı rolü olan ve derste olmayan kişiler.</summary>
    public async Task<IReadOnlyList<YardimciAdayiDto>> YardimciAdaylariAsync(Guid dersId, CancellationToken ct = default)
    {
        var ders = await GetirAsync(dersId, ct);
        return (await kullanicilar.BolumunKullanicilariAsync(ders.BolumId, ct))
            .Where(k => k.Aktif && k.RoluVar(Rol.Yardimci) && !ders.ErisebilirMi(k.Id))
            .OrderBy(k => k.AdSoyad, TurkceSiralama)
            .Select(k => new YardimciAdayiDto(k.Id, k.AdSoyad, k.Unvan, k.Eposta))
            .ToList();
    }

    public async Task<IReadOnlyList<EgitmenDto>> YardimciEkleAsync(Guid dersId, Guid kullaniciId, Guid atayanId, CancellationToken ct = default)
    {
        var ders = await GetirAsync(dersId, ct);
        var k = await kullanicilar.IdIleGetirAsync(kullaniciId, ct);
        if (k is null || !k.Aktif || !k.RoluVar(Rol.Yardimci) || k.BolumId != ders.BolumId)
        {
            throw new IsKuraliHatasi("Yardımcı olarak yalnız dersin bölümündeki aktif yardımcı öğretim elemanları atanabilir.");
        }

        ders.YardimciEkle(kullaniciId, atayanId, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return await YardimcilarAsync(ders, ct);
    }

    public async Task<IReadOnlyList<EgitmenDto>> YardimciCikarAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var ders = await GetirAsync(dersId, ct);
        ders.YardimciCikar(kullaniciId);
        await birimIs.KaydetAsync(ct);
        return await YardimcilarAsync(ders, ct);
    }

    public Task<DersteRol?> ErisimAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default) =>
        dersler.ErisimAsync(dersId, kullaniciId, ct);

    /// <summary>Dersi getirir; bölüm başkanının bölümünde değilse yetki hatası (403).</summary>
    public async Task<Ders> BolumunDersiAsync(Guid bolumId, Guid dersId, CancellationToken ct = default)
    {
        var ders = await dersler.GetirAsync(dersId, ct);
        if (ders is null || ders.BolumId != bolumId)
        {
            throw new YetkisizHatasi("Bu ders bölümünüze ait değil.");
        }

        if (ders.AkademikDonem!.SaltOkunur)
        {
            throw new IsKuraliHatasi("Dersin dönemi arşivlenmiş; kayıtlar salt okunur.");
        }

        return ders;
    }

    private async Task<Kullanici> BolumunOgretimElemaniAsync(Guid bolumId, Guid kullaniciId, CancellationToken ct)
    {
        var k = await kullanicilar.IdIleGetirAsync(kullaniciId, ct);
        if (k is null || k.BolumId != bolumId)
        {
            throw new YetkisizHatasi("Bu kullanıcı bölümünüze bağlı değil.");
        }

        return k.Aktif && k.RoluVar(Rol.OgretimElemani)
            ? k
            : throw new IsKuraliHatasi("Eğitmen olarak yalnız aktif öğretim elemanı atanabilir.");
    }

    private async Task<IReadOnlyList<EgitmenDto>> YardimcilarAsync(Ders ders, CancellationToken ct) =>
        Kisiler(
            ders.Yardimcilar.Select(y => y.KullaniciId),
            (await kullanicilar.IdlerleGetirAsync(ders.Yardimcilar.Select(y => y.KullaniciId).ToList(), ct)).ToDictionary(k => k.Id));

    private static List<EgitmenDto> Kisiler(IEnumerable<Guid> idler, IReadOnlyDictionary<Guid, Kullanici> kisiler) =>
        idler.Select(kisiler.GetValueOrDefault)
            .OfType<Kullanici>()
            .OrderBy(k => k.AdSoyad, TurkceSiralama)
            .Select(k => new EgitmenDto(k.Id, k.AdSoyad, k.Unvan))
            .ToList();

    private async Task<Ders> GetirAsync(Guid dersId, CancellationToken ct) =>
        await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");

    public static string DonemAdi(Donem donem) => donem switch
    {
        Donem.Guz => "Güz",
        Donem.Bahar => "Bahar",
        _ => donem.ToString(),
    };

    public static DersOzetiDto Ozet(Ders d) => Ozet(d, d.AkademikDonem!);

    private static DersOzetiDto Ozet(Ders d, AkademikDonem donem) =>
        new(d.Id, d.Kod, d.Ad, donem.Yil, donem.Donem, d.OgretimTuru, d.Sinif, donem.Durum);
}
