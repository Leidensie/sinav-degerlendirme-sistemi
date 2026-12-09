using Sds.Application.Auth;
using Sds.Application.Dersler;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.Kullanicilar;

/// <param name="DersSayisi">Eğitmeni olduğu ders sayısı (tüm yıllar).</param>
public record YonetimKullanicisiDto(
    Guid Id,
    string AdSoyad,
    string Eposta,
    string PersonelNo,
    string? Unvan,
    bool Yonetici,
    bool OgretimUyesi,
    bool Aktif,
    bool MustChangePassword,
    int DersSayisi);

public record KullaniciEkleIstegi(string AdSoyad, string Eposta, string PersonelNo, string? Unvan, bool Yonetici, bool OgretimUyesi);

/// <param name="VarsayilanSifre">Kullanıcıya iletilecek ilk şifre (e-posta @ öncesi + personel no + "*"); ilk girişte değiştirilir.</param>
public record KullaniciEklendiDto(YonetimKullanicisiDto Kullanici, string VarsayilanSifre);

public record RolIstegi(bool Yonetici, bool OgretimUyesi);

public record YonetimDersEgitmeniDto(Guid Id, string AdSoyad, bool Aktif);

public record YonetimDersiDto(Guid Id, string Kod, string Ad, string AkademikYil, Donem Donem, IReadOnlyList<YonetimDersEgitmeniDto> Egitmenler);

/// <param name="Yillar">Sistemde dersi olan akademik yıllar (yeniden eskiye).</param>
public record YonetimDersleriDto(string Yil, IReadOnlyList<string> Yillar, IReadOnlyList<YonetimDersiDto> Dersler);

public record EgitmenIstegi(Guid KullaniciId);

/// <summary>
/// Yönetim paneli › Kullanıcı İşlemleri (GEREKSINIMLER §11): öğretim üyesi ekleme, yönetici yetkisi verme/alma, pasifleştirme,
/// derslere eğitmen atama/çıkarma. Kurallar: yönetici kendi yönetici yetkisini alamaz ve kendini pasifleştiremez; dersi olan
/// kullanıcının öğretim üyesi rolü alınamaz; eğitmen olarak yalnız aktif öğretim üyesi atanır; dersin en az bir eğitmeni kalır.
/// Rol değişince ya da hesap pasifleşince kullanıcının oturumu düşer (güvenlik damgası).
/// </summary>
public class KullaniciYonetimServisi(
    IKullaniciDeposu kullanicilar,
    IDersDeposu dersler,
    ISifreHasher hasher,
    IBirimIs birimIs,
    AkademikTakvimKurali takvim,
    TimeProvider saat)
{
    public async Task<IReadOnlyList<YonetimKullanicisiDto>> ListeleAsync(CancellationToken ct = default)
    {
        var liste = await kullanicilar.TumuAsync(ct);
        var sayilar = await dersler.EgitmenDersSayilariAsync(ct);
        return liste.OrderByDescending(k => k.Aktif)
            .ThenBy(k => k.AdSoyad, StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true))
            .Select(k => Dto(k, sayilar.GetValueOrDefault(k.Id)))
            .ToList();
    }

    public async Task<KullaniciEklendiDto> EkleAsync(KullaniciEkleIstegi istek, CancellationToken ct = default)
    {
        var eposta = EpostaKurali.Normallestir(istek.Eposta);
        if (await kullanicilar.EpostaIleGetirAsync(eposta, ct) is not null)
        {
            throw new IsKuraliHatasi("Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var.");
        }

        var personelNo = istek.PersonelNo?.Trim() ?? string.Empty;
        if (personelNo.Length == 0 || personelNo.Length > 20 || !personelNo.All(char.IsLetterOrDigit))
        {
            throw new IsKuraliHatasi("Personel numarası boş olamaz; yalnız harf ve rakam içerir (en fazla 20 karakter).");
        }

        if (string.IsNullOrWhiteSpace(istek.AdSoyad) || istek.AdSoyad.Trim().Length > 100)
        {
            throw new IsKuraliHatasi("Ad soyad boş olamaz (en fazla 100 karakter).");
        }

        var sifre = SifreKurali.SifirlamaSifresi(eposta, personelNo);
        var kullanici = new Kullanici(istek.AdSoyad, eposta, personelNo, istek.Unvan, Roller(istek.Yonetici, istek.OgretimUyesi), hasher.Hashle(sifre));
        kullanicilar.Ekle(kullanici);
        await birimIs.KaydetAsync(ct);
        return new KullaniciEklendiDto(Dto(kullanici, 0), sifre);
    }

    public async Task<YonetimKullanicisiDto> RolleriDegistirAsync(Guid id, RolIstegi istek, Guid yapanId, CancellationToken ct = default)
    {
        var k = await GetirAsync(id, ct);
        var yeni = Roller(istek.Yonetici, istek.OgretimUyesi);
        if (id == yapanId && !yeni.HasFlag(Rol.Admin))
        {
            throw new IsKuraliHatasi("Kendi yönetici yetkinizi alamazsınız; başka bir yönetici almalıdır.");
        }

        var dersSayisi = (await dersler.EgitmenDersSayilariAsync(ct)).GetValueOrDefault(id);
        if (!yeni.HasFlag(Rol.OgretimUyesi) && k.RoluVar(Rol.OgretimUyesi) && dersSayisi > 0)
        {
            throw new IsKuraliHatasi($"Kullanıcı {dersSayisi} dersin eğitmeni; öğretim üyesi rolünü almadan önce derslerinden çıkarın.");
        }

        k.RolleriDegistir(yeni);
        await birimIs.KaydetAsync(ct);
        return Dto(k, dersSayisi);
    }

    public async Task<YonetimKullanicisiDto> AktiflikAsync(Guid id, bool aktif, Guid yapanId, CancellationToken ct = default)
    {
        if (id == yapanId && !aktif)
        {
            throw new IsKuraliHatasi("Kendi hesabınızı pasifleştiremezsiniz.");
        }

        var k = await GetirAsync(id, ct);
        if (aktif)
        {
            k.Aktiflestir();
        }
        else if (k.Aktif)
        {
            k.Pasiflestir();
        }

        await birimIs.KaydetAsync(ct);
        return Dto(k, (await dersler.EgitmenDersSayilariAsync(ct)).GetValueOrDefault(id));
    }

    /// <summary>Bir akademik yılın tüm dersleri ve eğitmenleri; yıl verilmezse içinde bulunulan yıl.</summary>
    public async Task<YonetimDersleriDto> DerslerAsync(string? yil, CancellationToken ct = default)
    {
        var secili = string.IsNullOrWhiteSpace(yil) ? takvim.Guncel(DateOnly.FromDateTime(saat.GetUtcNow().ToOffset(TimeSpan.FromHours(3)).DateTime)).Yil.ToString() : AkademikYil.Ayristir(yil).ToString();
        var yillar = (await dersler.TumYillarAsync(ct)).Append(secili).Distinct().OrderDescending(StringComparer.Ordinal).ToList();
        var liste = await dersler.YilinDersleriAsync(secili, ct);
        var egitmenler = (await kullanicilar.IdlerleGetirAsync(liste.SelectMany(d => d.Egitmenler.Select(e => e.KullaniciId)).Distinct().ToList(), ct))
            .ToDictionary(k => k.Id);
        return new YonetimDersleriDto(
            secili,
            yillar,
            liste.OrderBy(d => d.AkademikDonem?.Donem).ThenBy(d => d.Kod, StringComparer.Ordinal).Select(d => DersDto(d, egitmenler)).ToList());
    }

    public async Task<YonetimDersiDto> EgitmenEkleAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var ders = await DersGetirAsync(dersId, ct);
        var k = await GetirAsync(kullaniciId, ct);
        if (!k.Aktif || !k.RoluVar(Rol.OgretimUyesi))
        {
            throw new IsKuraliHatasi("Eğitmen olarak yalnız aktif öğretim üyesi atanabilir.");
        }

        if (ders.EgitmenMi(kullaniciId))
        {
            throw new IsKuraliHatasi($"{k.AdSoyad} zaten bu dersin eğitmeni.");
        }

        ders.EgitmenEkle(kullaniciId);
        await birimIs.KaydetAsync(ct);
        return await DersDtoAsync(ders, ct);
    }

    public async Task<YonetimDersiDto> EgitmenCikarAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var ders = await DersGetirAsync(dersId, ct);
        ders.EgitmenCikar(kullaniciId);
        await birimIs.KaydetAsync(ct);
        return await DersDtoAsync(ders, ct);
    }

    private static Rol Roller(bool yonetici, bool ogretimUyesi)
    {
        var rol = (yonetici ? Rol.Admin : Rol.Yok) | (ogretimUyesi ? Rol.OgretimUyesi : Rol.Yok);
        return rol == Rol.Yok ? throw new IsKuraliHatasi("Kullanıcının en az bir rolü olmalıdır (yönetici ya da öğretim üyesi).") : rol;
    }

    private async Task<Kullanici> GetirAsync(Guid id, CancellationToken ct) =>
        await kullanicilar.IdIleGetirAsync(id, ct) ?? throw new BulunamadiHatasi("Kullanıcı bulunamadı.");

    private async Task<Ders> DersGetirAsync(Guid id, CancellationToken ct) =>
        await dersler.GetirAsync(id, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");

    private async Task<YonetimDersiDto> DersDtoAsync(Ders ders, CancellationToken ct) =>
        DersDto(ders, (await kullanicilar.IdlerleGetirAsync(ders.Egitmenler.Select(e => e.KullaniciId).ToList(), ct)).ToDictionary(k => k.Id));

    private static YonetimDersiDto DersDto(Ders d, IReadOnlyDictionary<Guid, Kullanici> kullanicilar) => new(
        d.Id,
        d.Kod,
        d.Ad,
        d.AkademikDonem?.Yil ?? string.Empty,
        d.AkademikDonem?.Donem ?? default,
        d.Egitmenler.Select(e => kullanicilar.GetValueOrDefault(e.KullaniciId))
            .OfType<Kullanici>()
            .Select(k => new YonetimDersEgitmeniDto(k.Id, k.AdSoyad, k.Aktif))
            .ToList());

    private static YonetimKullanicisiDto Dto(Kullanici k, int dersSayisi) => new(
        k.Id, k.AdSoyad, k.Eposta, k.PersonelNo, k.Unvan, k.RoluVar(Rol.Admin), k.RoluVar(Rol.OgretimUyesi), k.Aktif, k.MustChangePassword, dersSayisi);
}
