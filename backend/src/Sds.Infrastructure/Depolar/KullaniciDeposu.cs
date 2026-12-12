using Microsoft.EntityFrameworkCore;
using Sds.Application.Kullanicilar;
using Sds.Domain.Kullanicilar;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class KullaniciDeposu(SdsDbContext db) : IKullaniciDeposu
{
    public Task<Kullanici?> IdIleGetirAsync(Guid id, CancellationToken ct = default) =>
        db.Kullanicilar.FirstOrDefaultAsync(k => k.Id == id, ct);

    public Task<Kullanici?> EpostaIleGetirAsync(string normalEposta, CancellationToken ct = default) =>
        db.Kullanicilar.FirstOrDefaultAsync(k => k.Eposta == normalEposta, ct);

    public async Task<IReadOnlyList<Kullanici>> IdlerleGetirAsync(IReadOnlyCollection<Guid> idler, CancellationToken ct = default) =>
        await db.Kullanicilar.Where(k => idler.Contains(k.Id)).ToListAsync(ct);

    public async Task<IReadOnlyList<Kullanici>> TumuAsync(CancellationToken ct = default) => await db.Kullanicilar.ToListAsync(ct);

    public async Task<IReadOnlyList<Kullanici>> BolumunKullanicilariAsync(Guid bolumId, CancellationToken ct = default) =>
        await db.Kullanicilar.Where(k => k.BolumId == bolumId).ToListAsync(ct);

    public Task<bool> HerhangiBiriVarMiAsync(CancellationToken ct = default) => db.Kullanicilar.AnyAsync(ct);

    public void Ekle(Kullanici kullanici) => db.Kullanicilar.Add(kullanici);
}
