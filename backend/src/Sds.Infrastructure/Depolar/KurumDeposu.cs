using Microsoft.EntityFrameworkCore;
using Sds.Application.Kurum;
using Sds.Domain.Kurum;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class KurumDeposu(SdsDbContext db) : IKurumDeposu
{
    public Task<Fakulte?> FakulteAsync(CancellationToken ct = default) => db.Fakulteler.OrderBy(f => f.Ad).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Bolum>> BolumlerAsync(CancellationToken ct = default) => await db.Bolumler.ToListAsync(ct);

    public Task<Bolum?> BolumAsync(Guid id, CancellationToken ct = default) => db.Bolumler.FirstOrDefaultAsync(b => b.Id == id, ct);

    public void Ekle(Fakulte fakulte) => db.Fakulteler.Add(fakulte);

    public void Ekle(Bolum bolum) => db.Bolumler.Add(bolum);
}
