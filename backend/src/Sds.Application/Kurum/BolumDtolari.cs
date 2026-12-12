using Sds.Application.Dersler;
using Sds.Domain.Dersler;

namespace Sds.Application.Kurum;

public record BolumOzetiDto(Guid Id, string Ad, string? FakulteAdi);

/// <param name="DersSayisi">Eğitmeni olduğu ders sayısı (tüm yıllar).</param>
/// <param name="YardimciDersSayisi">Yardımcısı olduğu ders sayısı (tüm yıllar).</param>
public record BolumKullanicisiDto(
    Guid Id,
    string AdSoyad,
    string Eposta,
    string PersonelNo,
    string? Unvan,
    bool OgretimElemani,
    bool Yardimci,
    bool BolumBaskani,
    bool Aktif,
    bool MustChangePassword,
    int DersSayisi,
    int YardimciDersSayisi);

public record BolumKullaniciEkleIstegi(string? AdSoyad, string? Eposta, string? PersonelNo, string? Unvan, bool OgretimElemani, bool Yardimci);

/// <param name="GeciciSifre">Rastgele ilk şifre; yalnız bu yanıtta görünür, ilk girişte değiştirilir.</param>
public record BolumKullaniciEklendiDto(BolumKullanicisiDto Kullanici, string GeciciSifre);

public record BolumRolIstegi(bool OgretimElemani, bool Yardimci);

public record BolumKisisiDto(Guid Id, string AdSoyad, bool Aktif);

public record BolumDersiDto(
    Guid Id,
    string Kod,
    string Ad,
    string Yil,
    Donem Donem,
    AkademikDonemDurumu DonemDurumu,
    OgretimTuru? OgretimTuru,
    int? Sinif,
    IReadOnlyList<BolumKisisiDto> Egitmenler,
    IReadOnlyList<BolumKisisiDto> Yardimcilar);

/// <param name="Yillar">Seçilebilecek yıllar (yeniden eskiye).</param>
/// <param name="AcikDonemler">Ders eklenebilecek (açık) dönemler.</param>
public record BolumDersleriDto(string Yil, IReadOnlyList<string> Yillar, IReadOnlyList<BolumDersiDto> Dersler, IReadOnlyList<AkademikDonemDto> AcikDonemler);

public record EgitmenIstegi(Guid KullaniciId);
