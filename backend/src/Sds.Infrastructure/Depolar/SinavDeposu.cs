using Microsoft.EntityFrameworkCore;
using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Application.DonemDegerlendirme;
using Sds.Application.Sinavlar;
using Sds.Domain.Ayarlar;
using Sds.Domain.Dersler;
using Sds.Domain.Notlandirma;
using Sds.Domain.Sinavlar;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class SinavDeposu(SdsDbContext db) : ISinavDeposu, IDersSinavSorgusu
{
    public Task<Sinav?> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        TamSorgu().FirstOrDefaultAsync(s => s.DersId == dersId && s.Tur == tur, ct);

    public async Task<IReadOnlyList<Sinav>> DersinSinavlariAsync(Guid dersId, CancellationToken ct = default) =>
        await TamSorgu().Where(s => s.DersId == dersId).ToListAsync(ct);

    public Task<bool> VarMiAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        db.Sinavlar.AnyAsync(s => s.DersId == dersId && s.Tur == tur, ct);

    public void Ekle(Sinav sinav) => db.Sinavlar.Add(sinav);

    public void Sil(Sinav sinav) => db.Sinavlar.Remove(sinav);

    public void IcerikEkle(SinavDosyaIcerigi icerik) => db.Set<SinavDosyaIcerigi>().Add(icerik);

    /// <summary>Tamamlanan adım taslak verisinden hesaplandığı için sınavlar (bir derste en fazla 3) tüm verisiyle yüklenir.</summary>
    public async Task<IReadOnlyList<DersSinavOzeti>> SinavlarAsync(Guid dersId, CancellationToken ct = default) =>
        (await TamSorgu().AsNoTracking().Where(s => s.DersId == dersId).ToListAsync(ct))
        .Select(s => new DersSinavOzeti(s.Tur, s.Format, s.Durum, s.TamamlananAdim))
        .ToList();

    private IQueryable<Sinav> TamSorgu() =>
        db.Sinavlar
            .Include(s => s.Dosyalar)
            .Include(s => s.OptikKayitlari)
            .Include(s => s.ListeOgrencileri)
            .Include(s => s.Anahtarlar)
            .Include(s => s.Ogrenciler)
            .Include(s => s.EkNotKalemleri).ThenInclude(k => k.Degerler)
            .Include(s => s.ElleDuzeltmeler)
            .Include(s => s.KitapcikEslemeleri)
            .Include(s => s.Ciktilar)
            .Include(s => s.PuanKayitlari)
            .AsSplitQuery();
}

public class SistemAyariDeposu(SdsDbContext db) : ISistemAyariDeposu
{
    public Task<SistemAyari?> GetirAsync(string anahtar, CancellationToken ct = default) =>
        db.SistemAyarlari.FirstOrDefaultAsync(a => a.Anahtar == anahtar, ct);

    public void Ekle(SistemAyari ayar) => db.SistemAyarlari.Add(ayar);
}

public class DonemDegerlendirmesiDeposu(SdsDbContext db) : IDonemDegerlendirmesiDeposu
{
    public Task<DonemDegerlendirmesi?> GetirAsync(Guid dersId, CancellationToken ct = default) =>
        db.DonemDegerlendirmeleri.Include(d => d.Ganolar).FirstOrDefaultAsync(d => d.DersId == dersId, ct);

    public void Ekle(DonemDegerlendirmesi kayit) => db.DonemDegerlendirmeleri.Add(kayit);
}
