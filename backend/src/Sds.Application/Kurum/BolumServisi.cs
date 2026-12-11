using System.Globalization;
using Sds.Application.Auth;
using Sds.Application.Dersler;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.Kurum;

/// <summary>
/// Bölüm başkanının ekranları (GEREKSINIMLER-v2 §1, §2): bölüm kullanıcıları (öğretim elemanı ve yardımcı hesapları, roller,
/// pasifleştirme, şifre sıfırlama) ve bölüm dersleri (eğitmen ataması). Rotadaki bölümün başkanı olmak API'deki
/// <c>BolumErisimHandler</c>'da denetlenir; burada her kaydın o bölüme ait olduğu denetlenir, değilse 403.
/// </summary>
public class BolumServisi(
    IKullaniciDeposu kullanicilar,
    IDersDeposu dersler,
    IAkademikDonemDeposu donemler,
    IKurumDeposu kurum,
    DersServisi dersServisi,
    ISifreHasher hasher,
    ISifreUretici sifreUretici,
    IBirimIs birimIs)
{
    private static readonly StringComparer TurkceSiralama = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);

    public async Task<BolumOzetiDto> OzetAsync(Guid bolumId, CancellationToken ct = default)
    {
        var bolum = await kurum.BolumAsync(bolumId, ct) ?? throw new BulunamadiHatasi("Bölüm bulunamadı.");
        return new BolumOzetiDto(bolum.Id, bolum.Ad, (await kurum.FakulteAsync(ct))?.Ad);
    }

    public async Task<IReadOnlyList<BolumKullanicisiDto>> KullanicilarAsync(Guid bolumId, CancellationToken ct = default)
    {
        var liste = await kullanicilar.BolumunKullanicilariAsync(bolumId, ct);
        var (egitmen, yardimci) = await SayilarAsync(ct);
        return liste.OrderByDescending(k => k.Aktif)
            .ThenBy(k => k.AdSoyad, TurkceSiralama)
            .Select(k => Dto(k, egitmen.GetValueOrDefault(k.Id), yardimci.GetValueOrDefault(k.Id)))
            .ToList();
    }

    /// <summary>Öğretim elemanı ya da yardımcı hesabı açar; rastgele geçici şifre yanıtta bir kez döner.</summary>
    public async Task<BolumKullaniciEklendiDto> KullaniciEkleAsync(Guid bolumId, BolumKullaniciEkleIstegi istek, CancellationToken ct = default)
    {
        var roller = Roller(istek.OgretimElemani, istek.Yardimci);
        var (kullanici, sifre) = await HesapAcAsync(istek.AdSoyad, istek.Eposta, istek.PersonelNo, istek.Unvan, roller, bolumId, ct);
        await birimIs.KaydetAsync(ct);
        return new BolumKullaniciEklendiDto(Dto(kullanici, 0, 0), sifre);
    }

    /// <summary>
    /// Öğretim elemanı / yardımcı rollerini değiştirir; bölüm başkanı rolü korunur (onu Dekanlık verir). Dersi olan kişinin
    /// ilgili rolü alınamaz.
    /// </summary>
    public async Task<BolumKullanicisiDto> RolleriDegistirAsync(Guid bolumId, Guid id, BolumRolIstegi istek, CancellationToken ct = default)
    {
        var k = await BolumKullanicisiAsync(bolumId, id, ct);
        var (egitmen, yardimci) = await SayilarAsync(ct);
        var dersSayisi = egitmen.GetValueOrDefault(id);
        var yardimciSayisi = yardimci.GetValueOrDefault(id);
        if (!istek.OgretimElemani && k.RoluVar(Rol.OgretimElemani) && dersSayisi > 0)
        {
            throw new IsKuraliHatasi($"Kullanıcı {dersSayisi} dersin eğitmeni; öğretim elemanı rolünü almadan önce derslerinden çıkarın.");
        }

        if (!istek.Yardimci && k.RoluVar(Rol.Yardimci) && yardimciSayisi > 0)
        {
            throw new IsKuraliHatasi($"Kullanıcı {yardimciSayisi} dersin yardımcısı; yardımcı rolünü almadan önce derslerden kaldırılmalıdır.");
        }

        var yeni = (k.Roller & ~(Rol.OgretimElemani | Rol.Yardimci))
            | (istek.OgretimElemani ? Rol.OgretimElemani : Rol.Yok)
            | (istek.Yardimci ? Rol.Yardimci : Rol.Yok);
        if (yeni == Rol.Yok)
        {
            throw new IsKuraliHatasi("Kullanıcının en az bir rolü olmalıdır (öğretim elemanı ya da yardımcı).");
        }

        k.RolleriDegistir(yeni);
        await birimIs.KaydetAsync(ct);
        return Dto(k, dersSayisi, yardimciSayisi);
    }

    public async Task<BolumKullanicisiDto> AktiflikAsync(Guid bolumId, Guid id, bool aktif, Guid yapanId, CancellationToken ct = default)
    {
        if (id == yapanId)
        {
            throw new IsKuraliHatasi("Kendi hesabınızı pasifleştiremezsiniz.");
        }

        var k = await BolumKullanicisiAsync(bolumId, id, ct);
        if (aktif)
        {
            k.Aktiflestir();
        }
        else if (k.Aktif)
        {
            k.Pasiflestir();
        }

        await birimIs.KaydetAsync(ct);
        var (egitmen, yardimci) = await SayilarAsync(ct);
        return Dto(k, egitmen.GetValueOrDefault(id), yardimci.GetValueOrDefault(id));
    }

    /// <summary>Bölüm kullanıcısının şifresini rastgele bir geçici şifreyle değiştirir (bölüm başkanının şifresini Dekanlık sıfırlar).</summary>
    public async Task<GeciciSifreDto> SifreSifirlaAsync(Guid bolumId, Guid id, Guid yapanId, CancellationToken ct = default)
    {
        if (id == yapanId)
        {
            throw new IsKuraliHatasi("Kendi şifrenizi buradan sıfırlayamazsınız; Şifre Değiştir ekranını kullanın.");
        }

        var k = await BolumKullanicisiAsync(bolumId, id, ct);
        if (k.RoluVar(Rol.BolumBaskani))
        {
            throw new YetkisizHatasi("Bölüm başkanının şifresini Dekanlık sıfırlar.");
        }

        var sifre = sifreUretici.GeciciSifre();
        k.SifreyiSifirla(hasher.Hashle(sifre));
        await birimIs.KaydetAsync(ct);
        return new GeciciSifreDto(k.Id, k.AdSoyad, k.Eposta, sifre);
    }

    public async Task<BolumDersleriDto> DerslerAsync(Guid bolumId, string? yil, CancellationToken ct = default)
    {
        var secili = string.IsNullOrWhiteSpace(yil) ? dersServisi.Guncel().Yil.ToString() : AkademikYil.Ayristir(yil).ToString();
        var tumDonemler = await donemler.TumuAsync(ct);
        var yillar = (await dersler.BolumunYillariAsync(bolumId, ct))
            .Concat(tumDonemler.Where(d => d.Durum == AkademikDonemDurumu.Acik).Select(d => d.Yil))
            .Append(secili)
            .Distinct()
            .OrderDescending(StringComparer.Ordinal)
            .ToList();
        var liste = await dersler.BolumunDersleriAsync(bolumId, secili, ct);
        var kisiler = (await kullanicilar.IdlerleGetirAsync(
                liste.SelectMany(d => d.Egitmenler.Select(e => e.KullaniciId).Concat(d.Yardimcilar.Select(y => y.KullaniciId))).Distinct().ToList(), ct))
            .ToDictionary(k => k.Id);
        var acik = tumDonemler.Where(d => d.Durum == AkademikDonemDurumu.Acik)
            .OrderByDescending(d => d.Yil, StringComparer.Ordinal)
            .ThenBy(d => d.Donem)
            .Select(d => new AkademikDonemDto(d.Id, d.Yil, d.Donem, d.Durum, 0))
            .ToList();
        return new BolumDersleriDto(
            secili,
            yillar,
            liste.OrderBy(d => d.AkademikDonem?.Donem).ThenBy(d => d.Kod, StringComparer.Ordinal).Select(d => DersDto(d, kisiler)).ToList(),
            acik);
    }

    public async Task<BolumDersiDto> EgitmenEkleAsync(Guid bolumId, Guid dersId, Guid kullaniciId, CancellationToken ct = default) =>
        await DersDtoAsync(await dersServisi.EgitmenEkleAsync(bolumId, dersId, kullaniciId, ct), ct);

    public async Task<BolumDersiDto> EgitmenCikarAsync(Guid bolumId, Guid dersId, Guid kullaniciId, CancellationToken ct = default) =>
        await DersDtoAsync(await dersServisi.EgitmenCikarAsync(bolumId, dersId, kullaniciId, ct), ct);

    /// <summary>
    /// Yeni hesap açar (henüz kaydetmez): e-posta tekil, personel no harf/rakam, ad soyad dolu. Şifre rastgele, ilk girişte değiştirilir.
    /// Dekanlık da bölüm başkanı hesabı açarken kullanır.
    /// </summary>
    public async Task<(Kullanici Kullanici, string Sifre)> HesapAcAsync(
        string? adSoyad, string? eposta, string? personelNo, string? unvan, Rol roller, Guid? bolumId, CancellationToken ct = default)
    {
        var normal = EpostaKurali.Normallestir(eposta ?? string.Empty);
        if (await kullanicilar.EpostaIleGetirAsync(normal, ct) is not null)
        {
            throw new IsKuraliHatasi("Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var.");
        }

        var no = personelNo?.Trim() ?? string.Empty;
        if (no.Length == 0 || no.Length > 20 || !no.All(char.IsLetterOrDigit))
        {
            throw new IsKuraliHatasi("Personel numarası boş olamaz; yalnız harf ve rakam içerir (en fazla 20 karakter).");
        }

        if (string.IsNullOrWhiteSpace(adSoyad) || adSoyad.Trim().Length > 100)
        {
            throw new IsKuraliHatasi("Ad soyad boş olamaz (en fazla 100 karakter).");
        }

        var sifre = sifreUretici.GeciciSifre();
        var kullanici = new Kullanici(adSoyad, normal, no, unvan, roller, hasher.Hashle(sifre), sifreDegistirmeli: true, bolumId: bolumId);
        kullanicilar.Ekle(kullanici);
        return (kullanici, sifre);
    }

    private async Task<Kullanici> BolumKullanicisiAsync(Guid bolumId, Guid id, CancellationToken ct)
    {
        var k = await kullanicilar.IdIleGetirAsync(id, ct);
        return k is not null && k.BolumId == bolumId ? k : throw new YetkisizHatasi("Bu kullanıcı bölümünüze bağlı değil.");
    }

    private async Task<(IReadOnlyDictionary<Guid, int> Egitmen, IReadOnlyDictionary<Guid, int> Yardimci)> SayilarAsync(CancellationToken ct) =>
        (await dersler.EgitmenDersSayilariAsync(ct), await dersler.YardimciDersSayilariAsync(ct));

    private static Rol Roller(bool ogretimElemani, bool yardimci)
    {
        var rol = (ogretimElemani ? Rol.OgretimElemani : Rol.Yok) | (yardimci ? Rol.Yardimci : Rol.Yok);
        return rol == Rol.Yok ? throw new IsKuraliHatasi("Kullanıcının en az bir rolü olmalıdır (öğretim elemanı ya da yardımcı).") : rol;
    }

    private async Task<BolumDersiDto> DersDtoAsync(Ders ders, CancellationToken ct) =>
        DersDto(
            ders,
            (await kullanicilar.IdlerleGetirAsync(
                ders.Egitmenler.Select(e => e.KullaniciId).Concat(ders.Yardimcilar.Select(y => y.KullaniciId)).ToList(), ct)).ToDictionary(k => k.Id));

    private static BolumDersiDto DersDto(Ders d, IReadOnlyDictionary<Guid, Kullanici> kisiler) => new(
        d.Id,
        d.Kod,
        d.Ad,
        d.AkademikDonem?.Yil ?? string.Empty,
        d.AkademikDonem?.Donem ?? default,
        d.AkademikDonem?.Durum ?? default,
        d.OgretimTuru,
        d.Sinif,
        Kisiler(d.Egitmenler.Select(e => e.KullaniciId), kisiler),
        Kisiler(d.Yardimcilar.Select(y => y.KullaniciId), kisiler));

    private static List<BolumKisisiDto> Kisiler(IEnumerable<Guid> idler, IReadOnlyDictionary<Guid, Kullanici> kisiler) =>
        idler.Select(kisiler.GetValueOrDefault).OfType<Kullanici>().Select(k => new BolumKisisiDto(k.Id, k.AdSoyad, k.Aktif)).ToList();

    private static BolumKullanicisiDto Dto(Kullanici k, int dersSayisi, int yardimciSayisi) => new(
        k.Id,
        k.AdSoyad,
        k.Eposta,
        k.PersonelNo,
        k.Unvan,
        k.RoluVar(Rol.OgretimElemani),
        k.RoluVar(Rol.Yardimci),
        k.RoluVar(Rol.BolumBaskani),
        k.Aktif,
        k.MustChangePassword,
        dersSayisi,
        yardimciSayisi);
}
