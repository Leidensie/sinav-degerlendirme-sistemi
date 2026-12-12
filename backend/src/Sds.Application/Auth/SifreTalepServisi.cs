using Sds.Application.Ortak;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

/// <summary>
/// Şifre sıfırlama taleplerinin kimin önüne düştüğü (GEREKSINIMLER-v2 §2): öğretim elemanı ve yardımcının talebi kendi bölüm başkanına,
/// bölüm başkanının ve Dekanlık hesabının talebi Dekanlığa.
/// </summary>
/// <param name="BolumId">Boşsa Dekanlık kapsamı; doluysa o bölümün başkanının kapsamı.</param>
public sealed record TalepKapsami(Guid IsleyenId, Guid? BolumId)
{
    public static TalepKapsami Dekanlik(Guid isleyenId) => new(isleyenId, null);

    public static TalepKapsami Bolum(Guid bolumId, Guid isleyenId) => new(isleyenId, bolumId);

    public bool Icerir(Kullanici k) =>
        k.Id != IsleyenId
        && (BolumId is { } b
            ? k.BolumId == b && !k.RoluVar(Rol.BolumBaskani) && !k.RoluVar(Rol.Dekanlik)
            : k.RoluVar(Rol.BolumBaskani) || k.RoluVar(Rol.Dekanlik));
}

/// <summary>Talepleri listeler, onaylar (rastgele geçici şifre bir kez gösterilir), reddeder. Kapsam dışı talep 403.</summary>
public class SifreTalepServisi(
    ISifreTalebiDeposu talepler,
    IBirimIs birimIs,
    ISifreHasher hasher,
    ISifreUretici sifreUretici,
    TimeProvider saat)
{
    public async Task<IReadOnlyList<SifreTalebiDto>> ListeleAsync(TalepKapsami kapsam, TalepDurumu durum, CancellationToken ct = default)
    {
        var liste = await talepler.ListeleAsync(durum, ct);
        return liste.Where(t => kapsam.Icerir(t.Kullanici!)).Select(Dto).ToList();
    }

    /// <summary>Talebi onaylar; şifre rastgele bir geçici şifreyle değişir ve ilk girişte değiştirilmesi zorunlu olur.</summary>
    public async Task<SifreTalebiOnayDto> OnaylaAsync(TalepKapsami kapsam, Guid talepId, CancellationToken ct = default)
    {
        var talep = await GetirAsync(kapsam, talepId, ct);
        var kullanici = talep.Kullanici!;

        talep.Onayla(kapsam.IsleyenId, saat.GetUtcNow());
        var sifre = sifreUretici.GeciciSifre();
        kullanici.SifreyiSifirla(hasher.Hashle(sifre));

        await birimIs.KaydetAsync(ct);
        return new SifreTalebiOnayDto(Dto(talep), sifre);
    }

    public async Task<SifreTalebiDto> ReddetAsync(TalepKapsami kapsam, Guid talepId, CancellationToken ct = default)
    {
        var talep = await GetirAsync(kapsam, talepId, ct);
        talep.Reddet(kapsam.IsleyenId, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return Dto(talep);
    }

    private async Task<SifreSifirlamaTalebi> GetirAsync(TalepKapsami kapsam, Guid id, CancellationToken ct)
    {
        var talep = await talepler.GetirAsync(id, ct) ?? throw new BulunamadiHatasi("Şifre sıfırlama talebi bulunamadı.");
        return kapsam.Icerir(talep.Kullanici!) ? talep : throw new YetkisizHatasi("Bu talebi işleme yetkiniz yok.");
    }

    private static SifreTalebiDto Dto(SifreSifirlamaTalebi t) =>
        new(t.Id, t.KullaniciId, t.Kullanici!.AdSoyad, t.Kullanici.Eposta, t.Tarih, t.Durum, t.IslemTarihi);
}
