using System.Globalization;
using Sds.Application.Auth;
using Sds.Application.Dersler;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;

namespace Sds.Application.Kurum;

/// <summary>
/// Dekanlık ekranları (GEREKSINIMLER-v2 §1): fakülte adı, bölümler ve bölüm başkanı ataması, başkanların şifre sıfırlaması,
/// akademik dönemleri açma / kapama / arşivleme. Notlandırma ve optik form ayarları <c>AyarYonetimServisi</c>'ndedir.
/// </summary>
public class DekanlikServisi(
    IKurumDeposu kurum,
    IKullaniciDeposu kullanicilar,
    IDersDeposu dersler,
    IAkademikDonemDeposu donemler,
    BolumServisi bolumServisi,
    ISifreHasher hasher,
    ISifreUretici sifreUretici,
    IBirimIs birimIs)
{
    private static readonly StringComparer TurkceSiralama = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);

    public async Task<FakulteDto> FakulteAsync(CancellationToken ct = default)
    {
        var f = await FakulteGetirAsync(ct);
        return new FakulteDto(f.Id, f.Ad);
    }

    public async Task<FakulteDto> FakulteAdiAsync(AdIstegi istek, CancellationToken ct = default)
    {
        var f = await FakulteGetirAsync(ct);
        f.AdDegistir(istek.Ad);
        await birimIs.KaydetAsync(ct);
        return new FakulteDto(f.Id, f.Ad);
    }

    public async Task<IReadOnlyList<BolumDto>> BolumlerAsync(CancellationToken ct = default)
    {
        var bolumler = await kurum.BolumlerAsync(ct);
        var tum = await kullanicilar.TumuAsync(ct);
        var dersSayilari = await dersler.BolumDersSayilariAsync(ct);
        return bolumler.OrderBy(b => b.Ad, TurkceSiralama).Select(b => Dto(b, tum, dersSayilari)).ToList();
    }

    public async Task<BolumDto> BolumEkleAsync(AdIstegi istek, CancellationToken ct = default)
    {
        var f = await FakulteGetirAsync(ct);
        var bolum = new Bolum(f.Id, istek.Ad);
        await AdTekilMiAsync(bolum.Ad, null, ct);
        kurum.Ekle(bolum);
        await birimIs.KaydetAsync(ct);
        return new BolumDto(bolum.Id, bolum.Ad, null, 0, 0);
    }

    public async Task<BolumDto> BolumAdiAsync(Guid bolumId, AdIstegi istek, CancellationToken ct = default)
    {
        var bolum = await BolumGetirAsync(bolumId, ct);
        bolum.AdDegistir(istek.Ad);
        await AdTekilMiAsync(bolum.Ad, bolum.Id, ct);
        await birimIs.KaydetAsync(ct);
        return await BolumDtoAsync(bolum, ct);
    }

    /// <summary>
    /// Bölüm başkanını atar: var olan kullanıcı (aynı bölümden ya da henüz bölümü olmayan, Dekanlık olmayan) seçilir ya da yeni hesap açılır.
    /// Önceki başkanın başkan rolü alınır; başka rolü kalmazsa öğretim elemanı olur. Bir bölümün tek başkanı vardır.
    /// </summary>
    public async Task<BaskanAtandiDto> BaskanAtaAsync(Guid bolumId, BaskanAtaIstegi istek, CancellationToken ct = default)
    {
        var bolum = await BolumGetirAsync(bolumId, ct);
        Kullanici yeni;
        string? sifre = null;
        if (istek.KullaniciId is { } id)
        {
            yeni = await kullanicilar.IdIleGetirAsync(id, ct) ?? throw new BulunamadiHatasi("Kullanıcı bulunamadı.");
            if (!yeni.Aktif)
            {
                throw new IsKuraliHatasi("Pasif bir kullanıcı bölüm başkanı olamaz.");
            }

            if (yeni.BolumId is { } b && b != bolumId)
            {
                throw new IsKuraliHatasi("Bu kullanıcı başka bir bölüme bağlı; yalnız bu bölümün kullanıcıları başkan olabilir.");
            }

            if (yeni.RoluVar(Rol.Dekanlik))
            {
                throw new IsKuraliHatasi("Dekanlık hesabı bölüm başkanı olarak atanamaz.");
            }
        }
        else
        {
            var roller = Rol.BolumBaskani | (istek.OgretimElemani ? Rol.OgretimElemani : Rol.Yok);
            (yeni, sifre) = await bolumServisi.HesapAcAsync(istek.AdSoyad, istek.Eposta, istek.PersonelNo, istek.Unvan, roller, bolumId, ct);
        }

        foreach (var eski in (await kullanicilar.BolumunKullanicilariAsync(bolumId, ct)).Where(k => k.Id != yeni.Id && k.RoluVar(Rol.BolumBaskani)))
        {
            var kalan = eski.Roller & ~Rol.BolumBaskani;
            eski.RolleriDegistir(kalan == Rol.Yok ? Rol.OgretimElemani : kalan);
        }

        yeni.BolumAta(bolumId);
        yeni.RolleriDegistir(yeni.Roller | Rol.BolumBaskani);
        await birimIs.KaydetAsync(ct);
        return new BaskanAtandiDto(await BolumDtoAsync(bolum, ct), sifre);
    }

    /// <summary>Bölüme bağlı aktif kullanıcılar (başkan atarken seçmek için).</summary>
    public async Task<IReadOnlyList<KisiDto>> BolumKullanicilariAsync(Guid bolumId, CancellationToken ct = default)
    {
        await BolumGetirAsync(bolumId, ct);
        return (await kullanicilar.BolumunKullanicilariAsync(bolumId, ct))
            .Where(k => k.Aktif)
            .OrderBy(k => k.AdSoyad, TurkceSiralama)
            .Select(k => new KisiDto(k.Id, k.AdSoyad, k.Eposta, k.Unvan, k.Aktif, k.MustChangePassword))
            .ToList();
    }

    /// <summary>Bölüm başkanının şifresini rastgele geçici şifreyle değiştirir; yalnız bölüm başkanları için.</summary>
    public async Task<GeciciSifreDto> BaskanSifreSifirlaAsync(Guid kullaniciId, CancellationToken ct = default)
    {
        var k = await kullanicilar.IdIleGetirAsync(kullaniciId, ct) ?? throw new BulunamadiHatasi("Kullanıcı bulunamadı.");
        if (!k.RoluVar(Rol.BolumBaskani))
        {
            throw new YetkisizHatasi("Dekanlık yalnız bölüm başkanlarının şifresini sıfırlar; diğer kullanıcıları bölüm başkanı sıfırlar.");
        }

        var sifre = sifreUretici.GeciciSifre();
        k.SifreyiSifirla(hasher.Hashle(sifre));
        await birimIs.KaydetAsync(ct);
        return new GeciciSifreDto(k.Id, k.AdSoyad, k.Eposta, sifre);
    }

    public async Task<IReadOnlyList<AkademikDonemDto>> DonemlerAsync(CancellationToken ct = default)
    {
        var sayilar = await dersler.DonemDersSayilariAsync(ct);
        return (await donemler.TumuAsync(ct))
            .OrderByDescending(d => d.Yil, StringComparer.Ordinal)
            .ThenByDescending(d => d.Donem)
            .Select(d => new AkademikDonemDto(d.Id, d.Yil, d.Donem, d.Durum, sayilar.GetValueOrDefault(d.Id)))
            .ToList();
    }

    /// <summary>Dönemi açar; zaten varsa hata (kapalıysa durumu değiştirilerek yeniden açılır).</summary>
    public async Task<AkademikDonemDto> DonemAcAsync(DonemAcIstegi istek, CancellationToken ct = default)
    {
        var yil = AkademikYil.Ayristir(istek.Yil);
        if (!Enum.IsDefined(istek.Donem))
        {
            throw new IsKuraliHatasi("Dönem geçersiz.");
        }

        if (await donemler.GetirAsync(yil.ToString(), istek.Donem, ct) is not null)
        {
            throw new IsKuraliHatasi($"{yil} {DersServisi.DonemAdi(istek.Donem)} dönemi zaten var.");
        }

        var donem = new AkademikDonem(yil, istek.Donem);
        donemler.Ekle(donem);
        await birimIs.KaydetAsync(ct);
        return new AkademikDonemDto(donem.Id, donem.Yil, donem.Donem, donem.Durum, 0);
    }

    public async Task<AkademikDonemDto> DonemDurumuAsync(Guid id, DonemDurumIstegi istek, CancellationToken ct = default)
    {
        var donem = await donemler.IdIleGetirAsync(id, ct) ?? throw new BulunamadiHatasi("Akademik dönem bulunamadı.");
        donem.DurumDegistir(istek.Durum);
        await birimIs.KaydetAsync(ct);
        return new AkademikDonemDto(donem.Id, donem.Yil, donem.Donem, donem.Durum, (await dersler.DonemDersSayilariAsync(ct)).GetValueOrDefault(id));
    }

    private async Task AdTekilMiAsync(string ad, Guid? haric, CancellationToken ct)
    {
        if ((await kurum.BolumlerAsync(ct)).Any(b => b.Id != haric && TurkceSiralama.Equals(b.Ad, ad)))
        {
            throw new IsKuraliHatasi($"\"{ad}\" adlı bir bölüm zaten var.");
        }
    }

    private async Task<Fakulte> FakulteGetirAsync(CancellationToken ct) =>
        await kurum.FakulteAsync(ct) ?? throw new BulunamadiHatasi("Fakülte kaydı bulunamadı.");

    private async Task<Bolum> BolumGetirAsync(Guid id, CancellationToken ct) =>
        await kurum.BolumAsync(id, ct) ?? throw new BulunamadiHatasi("Bölüm bulunamadı.");

    private async Task<BolumDto> BolumDtoAsync(Bolum b, CancellationToken ct) =>
        Dto(b, await kullanicilar.BolumunKullanicilariAsync(b.Id, ct), await dersler.BolumDersSayilariAsync(ct));

    private static BolumDto Dto(Bolum b, IReadOnlyList<Kullanici> kullanicilar, IReadOnlyDictionary<Guid, int> dersSayilari)
    {
        var uyeler = kullanicilar.Where(k => k.BolumId == b.Id).ToList();
        var baskan = uyeler.FirstOrDefault(k => k.RoluVar(Rol.BolumBaskani));
        return new BolumDto(
            b.Id,
            b.Ad,
            baskan is null ? null : new KisiDto(baskan.Id, baskan.AdSoyad, baskan.Eposta, baskan.Unvan, baskan.Aktif, baskan.MustChangePassword),
            uyeler.Count,
            dersSayilari.GetValueOrDefault(b.Id));
    }
}
