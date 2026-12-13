using Microsoft.EntityFrameworkCore;
using Sds.Application.OgrenmeCiktilari;
using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class OgrenmeCiktisiDeposu(SdsDbContext db) : IOgrenmeCiktisiDeposu
{
    public async Task<IReadOnlyList<OgrenmeCiktisi>> IdlerleGetirAsync(IReadOnlyCollection<Guid> idler, CancellationToken ct = default) =>
        idler.Count == 0 ? [] : await db.OgrenmeCiktilari.Where(c => idler.Contains(c.Id)).ToListAsync(ct);

    public void Ekle(OgrenmeCiktisi cikti) => db.OgrenmeCiktilari.Add(cikti);

    public async Task<IReadOnlyList<OgrenmeCiktisi>> DersKodlarininCiktilariAsync(IReadOnlyCollection<string> kodlar, CancellationToken ct = default) =>
        kodlar.Count == 0 ? [] : await db.OgrenmeCiktilari.Where(c => kodlar.Contains(c.DersKodu)).ToListAsync(ct);

    public async Task<IReadOnlyList<KopyaKaynagi>> KopyaKaynaklariAsync(string dersKodu, Guid haricSinavId, CancellationToken ct = default)
    {
        var satirlar = await (
                from c in db.Set<SinavCiktisi>()
                join s in db.Sinavlar on c.SinavId equals s.Id
                join d in db.Dersler on s.DersId equals d.Id
                join o in db.OgrenmeCiktilari on c.OgrenmeCiktisiId equals o.Id
                where d.Kod == dersKodu && s.Id != haricSinavId
                select new { s.Id, d.AkademikDonem!.Yil, d.AkademikDonem.Donem, s.Tur, s.SoruSayisi, c.Sira, c.OgrenmeCiktisiId, o.Aciklama, c.Sorular })
            .AsNoTracking()
            .ToListAsync(ct);

        return satirlar
            .GroupBy(x => x.Id)
            .Select(g =>
            {
                var ilk = g.First();
                return new KopyaKaynagi(
                    ilk.Id,
                    ilk.Yil,
                    ilk.Donem,
                    ilk.Tur,
                    ilk.SoruSayisi,
                    g.OrderBy(x => x.Sira).Select(x => new KopyaCiktisi(x.OgrenmeCiktisiId, x.Aciklama, x.Sorular)).ToList());
            })
            .OrderByDescending(k => k.Yil, StringComparer.Ordinal)
            .ThenByDescending(k => k.Donem)
            .ThenByDescending(k => k.Tur)
            .ToList();
    }
}

/// <summary>Çıktıların sistemdeki önceki sınavlardan getirildiği kaynak (Bologna bağlantısı yok; GEREKSINIMLER §7.5).</summary>
public class SistemOgrenmeCiktisiKaynagi(SdsDbContext db) : IOgrenmeCiktisiKaynagi
{
    public async Task<IReadOnlyList<KaynakCiktisi>> DersinCiktilariAsync(string dersKodu, CancellationToken ct = default)
    {
        var satirlar = await (
                from c in db.Set<SinavCiktisi>()
                join s in db.Sinavlar on c.SinavId equals s.Id
                join d in db.Dersler on s.DersId equals d.Id
                join o in db.OgrenmeCiktilari on c.OgrenmeCiktisiId equals o.Id
                where o.DersKodu == dersKodu
                select new { o.Id, o.Aciklama, o.OlusturmaTarihi, d.AkademikDonem!.Yil, d.AkademikDonem.Donem, s.Tur, c.Sira })
            .AsNoTracking()
            .ToListAsync(ct);

        var kullanilan = satirlar
            .GroupBy(x => x.Id)
            .Select(g => new
            {
                g.First().OlusturmaTarihi,
                Sira = g.Min(x => x.Sira),
                Cikti = new KaynakCiktisi(
                    g.Key,
                    g.First().Aciklama,
                    g.OrderByDescending(x => x.Yil, StringComparer.Ordinal).ThenByDescending(x => x.Donem).ThenByDescending(x => x.Tur)
                        .Select(x => $"{x.Yil} {(x.Donem == Donem.Guz ? "Güz" : "Bahar")} · {DersSilmeKurali.SinavTuruAdi(x.Tur)}")
                        .Distinct()
                        .ToList()),
            })
            .OrderBy(x => x.OlusturmaTarihi)
            .ThenBy(x => x.Sira)
            .ThenBy(x => x.Cikti.Aciklama, StringComparer.Ordinal)
            .Select(x => x.Cikti)
            .ToList();

        // Ders verisi aktarımından (Bologna) gelen çıktılar sınavda kullanılmamış olsa da listelenir: önce, kaynaktaki sırasıyla.
        var bologna = await db.OgrenmeCiktilari.AsNoTracking()
            .Where(o => o.DersKodu == dersKodu && o.Sira != null)
            .OrderBy(o => o.Sira)
            .Select(o => new { o.Id, o.Aciklama, o.Sira })
            .ToListAsync(ct);
        var kullanimlar = kullanilan.ToDictionary(c => c.Id, c => c.Kullanimlar);
        return bologna
            .Select(o => new KaynakCiktisi(o.Id, o.Aciklama, [$"Bologna ÖÇ{o.Sira}", .. kullanimlar.GetValueOrDefault(o.Id, [])]))
            .Concat(kullanilan.Where(c => bologna.All(o => o.Id != c.Id)))
            .ToList();
    }
}
