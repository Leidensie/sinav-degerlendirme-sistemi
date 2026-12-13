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
/// <param name="AdSoyad">Bilgi için (e-postası henüz bilinmeyen hocanın şablonda tanınması); karşılaştırmada kullanılmaz.</param>
public record KaynakAtama(int Satir, string DersKodu, string Eposta, AtamaRolu Rol, string? AdSoyad = null);

/// <summary>
/// E-postası olmayan kaynaktaki (Bologna sitesi) ders hocası: yalnız unvanlı adı bilinir. Bölümdeki kullanıcılarla adından eşleştirilir
/// (<see cref="HocaEslestirici"/>); eşleşmeyene hesap açılmaz.
/// </summary>
/// <param name="AdSoyad">Kaynakta yazıldığı gibi, unvanıyla ("DR. ÖĞRETİM ÜYESİ AYŞE YILDIZ").</param>
public record KaynakHoca(string DersKodu, string AdSoyad, AtamaRolu Rol);

/// <summary>Kaynağı okurken bulunan sorun. Hata varsa aktarım onaylanamaz.</summary>
public record AktarimHatasi(string Sayfa, int Satir, string Mesaj);

/// <summary>Ders veri kaynağından okunan her şey; satır düzeyindeki biçim hataları <see cref="Hatalar"/>'dadır.</summary>
/// <param name="Hocalar">E-postasız kaynaklarda (Bologna sitesi) adıyla bilinen ders hocaları; Excel'de boştur.</param>
/// <param name="Uyarilar">Kaynağın kendi uyarıları (önizlemede gösterilir, aktarımı engellemez).</param>
/// <param name="Etiket">Dosyası olmayan kaynağın önizlemede gösterilen adı (örn. sitenin adresi).</param>
public record DersVerisi(
    IReadOnlyList<KaynakDers> Dersler,
    IReadOnlyList<KaynakCikti> Ciktilar,
    IReadOnlyList<KaynakPersonel> Personel,
    IReadOnlyList<KaynakAtama> Atamalar,
    IReadOnlyList<AktarimHatasi> Hatalar,
    IReadOnlyList<KaynakHoca>? Hocalar = null,
    IReadOnlyList<string>? Uyarilar = null,
    string? Etiket = null);

/// <summary>
/// Bölüm ders verisinin kaynağı (GEREKSINIMLER-v2 §7): Excel şablonu (<see cref="DersVeriKaynaklari.Excel"/>) ya da Bologna sitesi
/// (<see cref="DersVeriKaynaklari.BolognaWeb"/>). Yeni bir kaynak yalnız bu arayüzün yeni bir uygulamasıdır; karşılaştırma, önizleme ve
/// uygulama aynı kalır.
/// </summary>
public interface IDersVeriKaynagi
{
    /// <summary>Kaynağın kodu (<see cref="DersVeriKaynaklari"/>).</summary>
    string Kod { get; }

    /// <summary>Arayüzde gösterilen ad ("Excel şablonu").</summary>
    string Ad { get; }

    /// <summary>
    /// Kaynağı okur. Kaynak hiç okunamıyorsa (dosya açılamıyor, site erişilemiyor) <see cref="Sds.Domain.IsKuraliHatasi"/>; satır sorunları
    /// sonuçtaki hatalardadır. Uzun süren kaynaklar ilerlemeyi <paramref name="ilerleme"/>'ye bildirir.
    /// </summary>
    Task<DersVerisi> OkuAsync(DersKaynagiIstegi istek, IProgress<KaynakIlerlemesi>? ilerleme = null, CancellationToken ct = default);
}

public static class DersVeriKaynaklari
{
    public const string Excel = "excel";
    public const string BolognaWeb = "bologna-web";
}

/// <summary>Kaynağa verilen girdi. Excel: <see cref="Icerik"/> ve <see cref="DosyaAdi"/>. Bologna sitesi: bölüm, fakülte ve seçmeli ders tercihi.</summary>
public record DersKaynagiIstegi(
    Stream? Icerik = null,
    string? DosyaAdi = null,
    Guid? BolumId = null,
    string? BolumAdi = null,
    string? FakulteAdi = null,
    bool SecmeliDersler = false);

/// <summary>"x / y ders kontrol edildi".</summary>
public record KaynakIlerlemesi(int Kontrol, int Toplam);

/// <summary>Boş şablon (sayfalar, başlıklar ve açıklama). Kaynak dosya tabanlı değilse olmayabilir.</summary>
public interface IDersVeriSablonu
{
    RaporDosyasi Sablon();

    /// <summary>Verilen veriyle doldurulmuş şablon (örn. Bologna'dan okunan dersler; e-postası bilinmeyen hocaların e-posta hücresi boş).</summary>
    RaporDosyasi Doldurulmus(DersVerisi veri, string dosyaAdi);
}

/// <summary>Uygulamada açılan hesapların tek seferlik geçici şifre listesi.</summary>
public record GeciciSifreSatiri(string AdSoyad, string Eposta, string PersonelNo, string Roller, string GeciciSifre);

public interface IGeciciSifreListesi
{
    RaporDosyasi Olustur(string bolumAdi, DateTimeOffset tarih, IReadOnlyList<GeciciSifreSatiri> satirlar);
}
