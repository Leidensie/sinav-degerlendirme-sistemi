using Sds.Application.Kullanicilar;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

public record GirisIstegi(string Eposta, string Sifre);

public record GirisYaniti(string Token, DateTimeOffset BitisZamani, KullaniciBilgisi Kullanici);

public record SifreDegistirIstegi(string MevcutSifre, string YeniSifre);

public record SifremiUnuttumIstegi(string Eposta);

public record SifreTalebiDto(
    Guid Id,
    Guid KullaniciId,
    string AdSoyad,
    string Eposta,
    DateTimeOffset Tarih,
    TalepDurumu Durum,
    DateTimeOffset? IslemTarihi);

/// <param name="GeciciSifre">Kullanıcıya iletilecek rastgele şifre; yalnız bu yanıtta görünür, ilk girişte değiştirilir.</param>
public record SifreTalebiOnayDto(SifreTalebiDto Talep, string GeciciSifre);
