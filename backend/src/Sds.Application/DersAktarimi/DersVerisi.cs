using Sds.Application.Raporlama;
using Sds.Domain.Dersler;

namespace Sds.Application.DersAktarimi;

/// <summary>Kaynaktaki bir ders (Bologna / Excel şablonu "Dersler" sayfası).</summary>
/// <param name="Satir">Kaynaktaki satır numarası (hata mesajları için; yoksa 0).</param>
/// <param name="Kod">Normalleştirilmiş ders kodu.</param>
/// <param name="Yariyil">Müfredattaki yarıyıl (1–12); sınıf = ⌈yarıyıl / 2⌉.</param>
public record KaynakDers(int Satir, string Kod, string Ad, int? Yariyil, Donem Donem, OgretimTuru? OgretimTuru, decimal? Kredi, decimal? Akts)
{
    public int? Sinif => Yariyil is { } y ? (y + 1) / 2 : null;
}

/// <summary>Bir dersin öğrenme çıktısı ("ÖğrenmeÇıktıları" sayfası).</summary>
public record KaynakCikti(int Satir, string DersKodu, int Sira, string Metin);

/// <summary>Öğretim elemanı ya da yardımcı ("Personel" sayfası).</summary>
/// <param name="Eposta">Normalleştirilmiş e-posta.</param>
public record KaynakPersonel(int Satir, string AdSoyad, string Eposta, string PersonelNo, string? Unvan, bool OgretimElemani, bool Yardimci);

public enum AtamaRolu
{
    OgretimElemani = 1,
    Yardimci = 2,
}

/// <summary>Derse kişi ataması ("DersAtamaları" sayfası).</summary>
public record KaynakAtama(int Satir, string DersKodu, string Eposta, AtamaRolu Rol);

/// <summary>Kaynağı okurken bulunan sorun. Hata varsa aktarım onaylanamaz.</summary>
public record AktarimHatasi(string Sayfa, int Satir, string Mesaj);

/// <summary>Ders veri kaynağından okunan her şey; satır düzeyindeki biçim hataları <see cref="Hatalar"/>'dadır.</summary>
public record DersVerisi(
    IReadOnlyList<KaynakDers> Dersler,
    IReadOnlyList<KaynakCikti> Ciktilar,
    IReadOnlyList<KaynakPersonel> Personel,
    IReadOnlyList<KaynakAtama> Atamalar,
    IReadOnlyList<AktarimHatasi> Hatalar);

/// <summary>
/// Bölüm ders verisinin kaynağı (GEREKSINIMLER-v2 §7). İlk uygulama Excel şablonudur; gerçek Bologna biçimi (dosya ya da servis) gelince
/// yalnız bu arayüzün yeni bir uygulaması eklenir, karşılaştırma ve uygulama aynı kalır.
/// </summary>
public interface IDersVeriKaynagi
{
    /// <summary>Arayüzde gösterilen ad ("Excel şablonu").</summary>
    string Ad { get; }

    /// <summary>Kaynak dosyayı okur. Dosya hiç açılamıyorsa <see cref="Sds.Domain.IsKuraliHatasi"/>; satır sorunları sonuçtaki hatalardadır.</summary>
    Task<DersVerisi> OkuAsync(Stream icerik, string dosyaAdi, CancellationToken ct = default);
}

/// <summary>Boş şablon (sayfalar, başlıklar ve açıklama). Kaynak dosya tabanlı değilse olmayabilir.</summary>
public interface IDersVeriSablonu
{
    RaporDosyasi Sablon();
}

/// <summary>Uygulamada açılan hesapların tek seferlik geçici şifre listesi.</summary>
public record GeciciSifreSatiri(string AdSoyad, string Eposta, string PersonelNo, string Roller, string GeciciSifre);

public interface IGeciciSifreListesi
{
    RaporDosyasi Olustur(string bolumAdi, DateTimeOffset tarih, IReadOnlyList<GeciciSifreSatiri> satirlar);
}
