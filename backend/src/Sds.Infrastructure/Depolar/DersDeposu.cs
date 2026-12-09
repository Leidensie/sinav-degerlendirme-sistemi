using Microsoft.EntityFrameworkCore;
using Sds.Application.Dersler;
using Sds.Domain.Dersler;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class DersDeposu(SdsDbContext db) : IDersDeposu, IAkademikDonemDeposu
{
    public Task<Ders?> GetirAsync(Guid id, CancellationToken ct = default) =>
        db.Dersler.Include(d => d.AkademikDonem).Include(d => d.Egitmenler).FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Ders>> EgitmeninDersleriAsync(Guid kullaniciId, string yil, CancellationToken ct = default) =>
        await db.Dersler
            .Include(d => d.AkademikDonem)
            .Where(d => d.AkademikDonem!.Yil == yil && d.Egitmenler.Any(e => e.KullaniciId == kullaniciId))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> EgitmeninYillariAsync(Guid kullaniciId, CancellationToken ct = default) =>
        await db.Dersler
            .Where(d => d.Egitmenler.Any(e => e.KullaniciId == kullaniciId))
            .Select(d => d.AkademikDonem!.Yil)
            .Distinct()
            .ToListAsync(ct);

    public Task<bool> KodVarMiAsync(Guid akademikDonemId, string normalKod, CancellationToken ct = default) =>
        db.Dersler.AnyAsync(d => d.AkademikDonemId == akademikDonemId && d.Kod == normalKod, ct);

    public async Task<IReadOnlyList<Ders>> YilinDersleriAsync(string yil, CancellationToken ct = default) =>
        await db.Dersler.Include(d => d.AkademikDonem).Include(d => d.Egitmenler).Where(d => d.AkademikDonem!.Yil == yil).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> TumYillarAsync(CancellationToken ct = default) =>
        await db.Dersler.Select(d => d.AkademikDonem!.Yil).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> EgitmenDersSayilariAsync(CancellationToken ct = default) =>
        await db.Set<DersEgitmen>().GroupBy(e => e.KullaniciId).Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi, ct);

    public Task<bool> EgitmenMiAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default) =>
        db.Set<DersEgitmen>().AnyAsync(e => e.DersId == dersId && e.KullaniciId == kullaniciId, ct);

    public void Ekle(Ders ders) => db.Dersler.Add(ders);

    public void Sil(Ders ders) => db.Dersler.Remove(ders);

    public Task<AkademikDonem?> GetirAsync(string yil, Donem donem, CancellationToken ct = default) =>
        db.AkademikDonemler.FirstOrDefaultAsync(d => d.Yil == yil && d.Donem == donem, ct);

    public void Ekle(AkademikDonem donem) => db.AkademikDonemler.Add(donem);
}
