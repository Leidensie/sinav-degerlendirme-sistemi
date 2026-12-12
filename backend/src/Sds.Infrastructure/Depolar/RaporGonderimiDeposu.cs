using Microsoft.EntityFrameworkCore;
using Sds.Application.Raporlar;
using Sds.Domain.Raporlar;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class RaporGonderimiDeposu(SdsDbContext db) : IRaporGonderimiDeposu
{
    private IQueryable<RaporGonderimi> Tam => db.RaporGonderimleri.Include(r => r.Gecmis);

    public async Task<IReadOnlyList<RaporGonderimi>> DersinRaporlariAsync(Guid dersId, CancellationToken ct = default) =>
        await Tam.Where(r => r.DersId == dersId).ToListAsync(ct);

    public Task<RaporGonderimi?> IdIleGetirAsync(Guid id, CancellationToken ct = default) => Tam.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<RaporGonderimi>> GonderilmislerAsync(Guid? bolumId, CancellationToken ct = default) =>
        await Tam.Where(r => r.Durum == RaporDurumu.Gonderildi && (bolumId == null || r.BolumId == bolumId))
            .OrderByDescending(r => r.GonderimTarihi)
            .ToListAsync(ct);

    public void Ekle(RaporGonderimi rapor) => db.RaporGonderimleri.Add(rapor);
}
