using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Dersler;

/// <summary>Ders panosundaki yıl seçici: güncel yıl/dönem ve seçilebilecek yıllar (yeniden eskiye).</summary>
public record AkademikYillarDto(string GuncelYil, Donem GuncelDonem, IReadOnlyList<string> Yillar);

/// <param name="Yil">"2026-2027" biçiminde akademik yıl.</param>
/// <param name="EgitmenId">Verilirse dersin eğitmeni olarak atanır (bölümün aktif öğretim elemanı olmalı).</param>
public record DersOlusturIstegi(string? Kod, string? Ad, string? Yil, Donem Donem, OgretimTuru? OgretimTuru, int? Sinif, Guid? EgitmenId = null);

/// <summary>Kod ve akademik dönem değiştirilemez.</summary>
public record DersGuncelleIstegi(string? Ad, OgretimTuru? OgretimTuru, int? Sinif);

/// <param name="Rol">Giriş yapan kullanıcının bu dersteki yeri (ders panosu); bölüm başkanı ekranlarında boş.</param>
public record DersOzetiDto(
    Guid Id,
    string Kod,
    string Ad,
    string Yil,
    Donem Donem,
    OgretimTuru? OgretimTuru,
    int? Sinif,
    AkademikDonemDurumu DonemDurumu = AkademikDonemDurumu.Acik,
    DersteRol? Rol = null);

public record EgitmenDto(Guid Id, string AdSoyad, string? Unvan);

/// <summary>Ders sayfasındaki Vize / Final / Bütünleme kartı. Sınav yoksa format, durum ve adım boştur.</summary>
/// <param name="TamamlananAdim">Taslakta sihirbazın tamamlanan son adımı ("Kaldığınız yerden devam edin").</param>
public record SinavKartiDto(SinavTuru Tur, bool SinavVar, SinavFormati? Format, SinavDurumu? Durum, int? TamamlananAdim);

public record DersDetayDto(
    Guid Id,
    string Kod,
    string Ad,
    string Yil,
    Donem Donem,
    OgretimTuru? OgretimTuru,
    int? Sinif,
    IReadOnlyList<EgitmenDto> Egitmenler,
    IReadOnlyList<SinavKartiDto> Sinavlar,
    bool DonemDegerlendirmeAcik,
    string? DonemDegerlendirmeAciklamasi,
    bool Silinebilir,
    DersteRol Rolum,
    IReadOnlyList<EgitmenDto> Yardimcilar,
    AkademikDonemDurumu DonemDurumu,
    string? BolumAdi);

/// <summary>Dersin eğitmeninin yardımcı olarak atayabileceği kişi (bölümün aktif yardımcı öğretim elemanları).</summary>
public record YardimciAdayiDto(Guid Id, string AdSoyad, string? Unvan, string Eposta);

public record YardimciIstegi(Guid KullaniciId);
