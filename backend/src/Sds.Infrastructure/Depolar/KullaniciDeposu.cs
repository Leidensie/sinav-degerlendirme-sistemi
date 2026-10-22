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

    public Task<bool> HerhangiBiriVarMiAsync(CancellationToken ct = default) => db.Kullanicilar.AnyAsync(ct);

    public void Ekle(Kullanici kullanici) => db.Kullanicilar.Add(kullanici);
}
