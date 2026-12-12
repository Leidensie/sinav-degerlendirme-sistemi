using Sds.Application.Ortak;
using Sds.Application.Raporlama;
using Sds.Domain;
using Sds.Domain.IslemKayitlari;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.IslemKayitlari;

/// <summary>Kayıtların görünürlüğü (GEREKSINIMLER-v2 §3).</summary>
public enum IslemKapsami
{
    /// <summary>Dekanlık: tüm kayıtlar.</summary>
    Fakulte,

    /// <summary>Bölüm başkanı: kendi bölümündeki kayıtlar.</summary>
    Bolum,

    /// <summary>Öğretim elemanı: kendi kayıtları ve eğitmeni olduğu derslerde yardımcılarının kayıtları. Yardımcı: yalnız kendi kayıtları.</summary>
    Kendi,
}

/// <summary>İsteği yapan kullanıcı (token'dan).</summary>
public record IsteyenKullanici(Guid Id, Rol Roller, Guid? BolumId);

/// <param name="Bitis">Dahil (gün sonu).</param>
public record IslemKaydiSuzgeci(DateOnly? Baslangic, DateOnly? Bitis, Guid? KullaniciId, IslemTuru? Tur, Guid? DersId);

/// <summary>Depoya giden sorgu: kapsam ve filtre çözülmüş.</summary>
/// <param name="KapsamBolumId">Bölüm kapsamında bölüm.</param>
/// <param name="KapsamKullaniciId">"Kendi" kapsamında kullanıcı.</param>
/// <param name="YardimcilariDahil">"Kendi" kapsamında, eğitmeni olunan derslerdeki yardımcı kayıtları da gelsin.</param>
public record IslemKaydiSorgusu(
    IslemKapsami Kapsam,
    Guid? KapsamBolumId,
    Guid? KapsamKullaniciId,
    bool YardimcilariDahil,
    DateTimeOffset? Baslangic,
    DateTimeOffset? Bitis,
    Guid? KullaniciId,
    IslemTuru? Tur,
    Guid? DersId,
    int Sinir);

public interface IIslemKaydiDeposu
{
    /// <summary>Kaydı ekler ve hemen kaydeder (işlemin kendi kaydından bağımsız).</summary>
    Task EkleAsync(IslemKaydi kayit, CancellationToken ct = default);

    /// <summary>Yeniden eskiye.</summary>
    Task<IReadOnlyList<IslemKaydi>> ListeleAsync(IslemKaydiSorgusu sorgu, CancellationToken ct = default);
}

public record IslemKaydiDto(
    Guid Id,
    DateTimeOffset Tarih,
    Guid? KullaniciId,
    string KullaniciAdi,
    string Rol,
    IslemTuru Tur,
    string TurAdi,
    Guid? DersId,
    string? DersEtiketi,
    string? Sinav,
    string Aciklama,
    string? Ayrinti);

public record SecenekDto(Guid Id, string Ad);

/// <param name="Sinirda">Sonuç sayısı sınıra ulaştı; daha eski kayıtlar için filtre daraltılmalı.</param>
/// <param name="Kullanicilar">Listede geçen kullanıcılar (filtre seçenekleri).</param>
/// <param name="Dersler">Listede geçen dersler (filtre seçenekleri).</param>
public record IslemKayitlariDto(
    IslemKapsami Kapsam,
    IReadOnlyList<IslemKaydiDto> Kayitlar,
    bool Sinirda,
    IReadOnlyList<SecenekDto> Kullanicilar,
    IReadOnlyList<SecenekDto> Dersler);

public record IslemKayitlariExcelVerisi(IslemKapsami Kapsam, IReadOnlyList<IslemKaydiDto> Kayitlar, DateTimeOffset Olusturma);

/// <summary>İşlem kayıtları ekranı ve Excel'i (GEREKSINIMLER-v2 §3). Kapsam isteyenin rolüyle denetlenir.</summary>
public class IslemKaydiServisi(IIslemKaydiDeposu depo, IRaporOlusturucu<IslemKayitlariExcelVerisi> excel, TimeProvider saat)
{
    public const int EkranSiniri = 1000;
    public const int ExcelSiniri = 20000;

    private static readonly StringComparer Siralama = StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), false);

    /// <summary>Türkiye saati: gün sınırları buna göre.</summary>
    private static readonly TimeSpan Yerel = TimeSpan.FromHours(3);

    public async Task<IslemKayitlariDto> ListeAsync(IsteyenKullanici kim, IslemKapsami kapsam, IslemKaydiSuzgeci filtre, CancellationToken ct = default)
    {
        var kayitlar = await depo.ListeleAsync(Sorgu(kim, kapsam, filtre, EkranSiniri + 1), ct);
        var dtolar = kayitlar.Take(EkranSiniri).Select(Dto).ToList();
        return new IslemKayitlariDto(
            kapsam,
            dtolar,
            kayitlar.Count > EkranSiniri,
            dtolar.Where(k => k.KullaniciId is not null).DistinctBy(k => k.KullaniciId).Select(k => new SecenekDto(k.KullaniciId!.Value, k.KullaniciAdi))
                .OrderBy(s => s.Ad, Siralama).ToList(),
            dtolar.Where(k => k.DersId is not null).DistinctBy(k => k.DersId).Select(k => new SecenekDto(k.DersId!.Value, k.DersEtiketi ?? ""))
                .OrderBy(s => s.Ad, Siralama).ToList());
    }

    public async Task<RaporDosyasi> ExcelAsync(IsteyenKullanici kim, IslemKapsami kapsam, IslemKaydiSuzgeci filtre, CancellationToken ct = default)
    {
        var kayitlar = await depo.ListeleAsync(Sorgu(kim, kapsam, filtre, ExcelSiniri), ct);
        return excel.Olustur(new IslemKayitlariExcelVerisi(kapsam, kayitlar.Select(Dto).ToList(), saat.GetUtcNow()));
    }

    public static IslemKaydiSorgusu Sorgu(IsteyenKullanici kim, IslemKapsami kapsam, IslemKaydiSuzgeci f, int sinir)
    {
        var izinli = kapsam switch
        {
            IslemKapsami.Fakulte => kim.Roller.HasFlag(Rol.Dekanlik),
            IslemKapsami.Bolum => kim.Roller.HasFlag(Rol.BolumBaskani) && kim.BolumId is not null,
            IslemKapsami.Kendi => kim.Roller.HasFlag(Rol.OgretimElemani) || kim.Roller.HasFlag(Rol.Yardimci),
            _ => false,
        };
        if (!izinli)
        {
            throw new YetkisizHatasi("Bu işlem kayıtlarını görme yetkiniz yok.");
        }

        if (f.Baslangic is { } b && f.Bitis is { } e && e < b)
        {
            throw new IsKuraliHatasi("Bitiş tarihi başlangıçtan önce olamaz.");
        }

        return new IslemKaydiSorgusu(
            kapsam,
            kapsam == IslemKapsami.Bolum ? kim.BolumId : null,
            kapsam == IslemKapsami.Kendi ? kim.Id : null,
            kapsam == IslemKapsami.Kendi && kim.Roller.HasFlag(Rol.OgretimElemani),
            f.Baslangic is { } bas ? new DateTimeOffset(bas.ToDateTime(TimeOnly.MinValue), Yerel) : null,
            f.Bitis is { } bit ? new DateTimeOffset(bit.AddDays(1).ToDateTime(TimeOnly.MinValue), Yerel) : null,
            f.KullaniciId,
            f.Tur,
            f.DersId,
            sinir);
    }

    private static IslemKaydiDto Dto(IslemKaydi k) =>
        new(k.Id, k.Tarih, k.KullaniciId, k.KullaniciAdi, k.Rol, k.Tur, IslemKaydi.TurAdi(k.Tur), k.DersId, k.DersEtiketi, k.Sinav, k.Aciklama, k.Ayrinti);
}

/// <summary>
/// İsteğin işlem kaydına servisin eklemek istediği bilgi (örn. yapay zeka çağrısında model adı). İstek başına bir tane (scoped);
/// API'deki işlem kaydı filtresi açıklamanın sonuna ekler.
/// </summary>
public class IslemBaglami
{
    private readonly List<string> _ekler = [];

    public IReadOnlyList<string> Ekler => _ekler;

    public void Ekle(string metin)
    {
        if (!string.IsNullOrWhiteSpace(metin))
        {
            _ekler.Add(metin.Trim());
        }
    }
}
