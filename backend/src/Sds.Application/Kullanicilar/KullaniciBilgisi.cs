using Sds.Domain.Kullanicilar;

namespace Sds.Application.Kullanicilar;

public record KullaniciBilgisi(
    Guid Id,
    string AdSoyad,
    string Eposta,
    string? Unvan,
    IReadOnlyList<string> Roller,
    bool MustChangePassword,
    Guid? BolumId = null,
    string? BolumAdi = null)
{
    public static KullaniciBilgisi Olustur(Kullanici k, string? bolumAdi = null) =>
        new(k.Id, k.AdSoyad, k.Eposta, k.Unvan, RolAdlari(k.Roller), k.MustChangePassword, k.BolumId, bolumAdi);

    /// <summary>Bayrak enum'unu tek tek rol adlarına açar (JWT rol claim'leri ve API yanıtı için).</summary>
    public static IReadOnlyList<string> RolAdlari(Rol roller) =>
        Enum.GetValues<Rol>()
            .Where(r => r != Rol.Yok && roller.HasFlag(r))
            .Select(r => r.ToString())
            .ToList();
}
