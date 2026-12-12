using Microsoft.EntityFrameworkCore;
using Sds.Application.Dersler;
using Sds.Domain.Dersler;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class DersDeposu(SdsDbContext db) : IDersDeposu, IAkademikDonemDeposu
{
    private IQueryable<Ders> Tam => db.Dersler.Include(d => d.AkademikDonem).Include(d => d.Egitmenler).Include(d => d.Yardimcilar);

    public Task<Ders?> GetirAsync(Guid id, CancellationToken ct = default) => Tam.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Ders>> KullanicininDersleriAsync(Guid kullaniciId, string yil, CancellationToken ct = default) =>
        await Tam
            .Where(d => d.AkademikDonem!.Yil == yil
                && (d.Egitmenler.Any(e => e.KullaniciId == kullaniciId) || d.Yardimcilar.Any(y => y.KullaniciId == kullaniciId)))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> KullanicininYillariAsync(Guid kullaniciId, CancellationToken ct = default) =>
        await db.Dersler
            .Where(d => d.Egitmenler.Any(e => e.KullaniciId == kullaniciId) || d.Yardimcilar.Any(y => y.KullaniciId == kullaniciId))
            .Select(d => d.AkademikDonem!.Yil)
            .Distinct()
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Ders>> BolumunDersleriAsync(Guid bolumId, string yil, CancellationToken ct = default) =>
        await Tam.Where(d => d.BolumId == bolumId && d.AkademikDonem!.Yil == yil).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> BolumunYillariAsync(Guid bolumId, CancellationToken ct = default) =>
        await db.Dersler.Where(d => d.BolumId == bolumId).Select(d => d.AkademikDonem!.Yil).Distinct().ToListAsync(ct);

    public Task<bool> KodVarMiAsync(Guid akademikDonemId, string normalKod, CancellationToken ct = default) =>
        db.Dersler.AnyAsync(d => d.AkademikDonemId == akademikDonemId && d.Kod == normalKod, ct);

    public async Task<IReadOnlyDictionary<Guid, int>> EgitmenDersSayilariAsync(CancellationToken ct = default) =>
        await db.Set<DersEgitmen>().GroupBy(e => e.KullaniciId).Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi, ct);

    public async Task<IReadOnlyDictionary<Guid, int>> YardimciDersSayilariAsync(CancellationToken ct = default) =>
        await db.Set<DersYardimci>().GroupBy(e => e.KullaniciId).Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi, ct);

    public async Task<IReadOnlyDictionary<Guid, int>> BolumDersSayilariAsync(CancellationToken ct = default) =>
        await db.Dersler.GroupBy(d => d.BolumId).Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi, ct);

    public async Task<IReadOnlyDictionary<Guid, int>> DonemDersSayilariAsync(CancellationToken ct = default) =>
        await db.Dersler.GroupBy(d => d.AkademikDonemId).Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi, ct);

    public async Task<DersteRol?> ErisimAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        if (await db.Set<DersEgitmen>().AnyAsync(e => e.DersId == dersId && e.KullaniciId == kullaniciId, ct))
        {
            return DersteRol.Egitmen;
        }

        return await db.Set<DersYardimci>().AnyAsync(y => y.DersId == dersId && y.KullaniciId == kullaniciId, ct) ? DersteRol.Yardimci : null;
    }

    public Task<bool> SaltOkunurMuAsync(Guid dersId, CancellationToken ct = default) =>
        db.Dersler.AnyAsync(d => d.Id == dersId && d.AkademikDonem!.Durum == AkademikDonemDurumu.Arsiv, ct);

    public void Ekle(Ders ders) => db.Dersler.Add(ders);

    public void Sil(Ders ders) => db.Dersler.Remove(ders);

    public Task<AkademikDonem?> GetirAsync(string yil, Donem donem, CancellationToken ct = default) =>
        db.AkademikDonemler.FirstOrDefaultAsync(d => d.Yil == yil && d.Donem == donem, ct);

    public Task<AkademikDonem?> IdIleGetirAsync(Guid id, CancellationToken ct = default) =>
        db.AkademikDonemler.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<AkademikDonem>> TumuAsync(CancellationToken ct = default) => await db.AkademikDonemler.ToListAsync(ct);

    public void Ekle(AkademikDonem donem) => db.AkademikDonemler.Add(donem);
}
