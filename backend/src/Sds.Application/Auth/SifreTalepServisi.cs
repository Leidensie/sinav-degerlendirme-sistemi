using Sds.Application.Ortak;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

/// <summary>Yönetici tarafı: şifre sıfırlama taleplerini listeler, onaylar, reddeder.</summary>
public class SifreTalepServisi(
    ISifreTalebiDeposu talepler,
    IBirimIs birimIs,
    ISifreHasher hasher,
    TimeProvider saat)
{
    public async Task<IReadOnlyList<SifreTalebiDto>> ListeleAsync(TalepDurumu durum, CancellationToken ct = default)
    {
        var liste = await talepler.ListeleAsync(durum, ct);
        return liste.Select(Dto).ToList();
    }

    /// <summary>Talebi onaylar; şifre <see cref="SifreKurali.SifirlamaSifresi"/> kuralına döner ve değiştirme zorunlu olur.</summary>
    public async Task<SifreTalebiDto> OnaylaAsync(Guid talepId, Guid isleyenId, CancellationToken ct = default)
    {
        var talep = await GetirAsync(talepId, ct);
        var kullanici = talep.Kullanici!;

        talep.Onayla(isleyenId, saat.GetUtcNow());
        kullanici.SifreyiSifirla(hasher.Hashle(SifreKurali.SifirlamaSifresi(kullanici.Eposta, kullanici.PersonelNo)));

        await birimIs.KaydetAsync(ct);
        return Dto(talep);
    }

    public async Task<SifreTalebiDto> ReddetAsync(Guid talepId, Guid isleyenId, CancellationToken ct = default)
    {
        var talep = await GetirAsync(talepId, ct);
        talep.Reddet(isleyenId, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return Dto(talep);
    }

    private async Task<SifreSifirlamaTalebi> GetirAsync(Guid id, CancellationToken ct) =>
        await talepler.GetirAsync(id, ct) ?? throw new BulunamadiHatasi("Şifre sıfırlama talebi bulunamadı.");

    private static SifreTalebiDto Dto(SifreSifirlamaTalebi t) =>
        new(t.Id, t.KullaniciId, t.Kullanici!.AdSoyad, t.Kullanici.Eposta, t.Tarih, t.Durum, t.IslemTarihi);
}
