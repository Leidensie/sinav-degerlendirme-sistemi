using Sds.Domain.Dersler;

namespace Sds.Application.Kurum;

public record FakulteDto(Guid Id, string Ad);

public record AdIstegi(string Ad);

public record KisiDto(Guid Id, string AdSoyad, string Eposta, string? Unvan, bool Aktif, bool MustChangePassword);

/// <param name="KullaniciSayisi">Bölüme bağlı kullanıcılar (başkan dahil).</param>
public record BolumDto(Guid Id, string Ad, KisiDto? Baskan, int KullaniciSayisi, int DersSayisi);

/// <summary>
/// Bölüm başkanı atama: ya var olan bir kullanıcı (<paramref name="KullaniciId"/>) seçilir ya da yeni hesap bilgileri verilir.
/// <paramref name="OgretimElemani"/> yeni hesaba ayrıca öğretim elemanı rolü verir (ders de verecekse).
/// </summary>
public record BaskanAtaIstegi(Guid? KullaniciId, string? AdSoyad, string? Eposta, string? PersonelNo, string? Unvan, bool OgretimElemani);

/// <param name="GeciciSifre">Yalnız yeni hesap açıldıysa; bir kez gösterilir, ilk girişte değiştirilir.</param>
public record BaskanAtandiDto(BolumDto Bolum, string? GeciciSifre);

/// <summary>Sıfırlanan ya da yeni açılan hesabın geçici şifresi; yalnız bu yanıtta görünür.</summary>
public record GeciciSifreDto(Guid KullaniciId, string AdSoyad, string Eposta, string GeciciSifre);

public record AkademikDonemDto(Guid Id, string Yil, Donem Donem, AkademikDonemDurumu Durum, int DersSayisi);

public record DonemAcIstegi(string? Yil, Donem Donem);

public record DonemDurumIstegi(AkademikDonemDurumu Durum);
