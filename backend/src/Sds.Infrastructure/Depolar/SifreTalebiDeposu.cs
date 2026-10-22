using Microsoft.EntityFrameworkCore;
using Sds.Application.Auth;
using Sds.Domain.Kullanicilar;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class SifreTalebiDeposu(SdsDbContext db) : ISifreTalebiDeposu
{
    public Task<SifreSifirlamaTalebi?> GetirAsync(Guid id, CancellationToken ct = default) =>
        db.SifreSifirlamaTalepleri.Include(t => t.Kullanici).FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<bool> BekleyenVarMiAsync(Guid kullaniciId, CancellationToken ct = default) =>
        db.SifreSifirlamaTalepleri.AnyAsync(t => t.KullaniciId == kullaniciId && t.Durum == TalepDurumu.Bekleyen, ct);

    public async Task<IReadOnlyList<SifreSifirlamaTalebi>> ListeleAsync(TalepDurumu durum, CancellationToken ct = default) =>
        await db.SifreSifirlamaTalepleri
            .Include(t => t.Kullanici)
            .Where(t => t.Durum == durum)
            .OrderByDescending(t => t.Tarih)
            .ToListAsync(ct);

    public void Ekle(SifreSifirlamaTalebi talep) => db.SifreSifirlamaTalepleri.Add(talep);
}
