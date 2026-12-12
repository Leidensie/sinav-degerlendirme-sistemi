using Microsoft.EntityFrameworkCore;
using Sds.Application.IslemKayitlari;
using Sds.Domain.IslemKayitlari;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class IslemKaydiDeposu(SdsDbContext db) : IIslemKaydiDeposu
{
    public async Task EkleAsync(IslemKaydi kayit, CancellationToken ct = default)
    {
        db.IslemKayitlari.Add(kayit);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<IslemKaydi>> ListeleAsync(IslemKaydiSorgusu s, CancellationToken ct = default)
    {
        var q = db.IslemKayitlari.AsNoTracking();
        switch (s.Kapsam)
        {
            case IslemKapsami.Bolum:
                q = q.Where(k => k.BolumId == s.KapsamBolumId);
                break;
            case IslemKapsami.Kendi when s.YardimcilariDahil:
                // Kendi kayıtları + eğitmeni olduğu derslerde o dersin yardımcılarının kayıtları.
                q = q.Where(k => k.KullaniciId == s.KapsamKullaniciId
                    || db.Dersler.Any(d => d.Id == k.DersId
                        && d.Egitmenler.Any(e => e.KullaniciId == s.KapsamKullaniciId)
                        && d.Yardimcilar.Any(y => y.KullaniciId == k.KullaniciId)));
                break;
            case IslemKapsami.Kendi:
                q = q.Where(k => k.KullaniciId == s.KapsamKullaniciId);
                break;
        }

        if (s.Baslangic is { } b)
        {
            q = q.Where(k => k.Tarih >= b.ToUniversalTime());
        }

        if (s.Bitis is { } e)
        {
            q = q.Where(k => k.Tarih < e.ToUniversalTime());
        }

        if (s.KullaniciId is { } kid)
        {
            q = q.Where(k => k.KullaniciId == kid);
        }

        if (s.Tur is { } tur)
        {
            q = q.Where(k => k.Tur == tur);
        }

        if (s.DersId is { } did)
        {
            q = q.Where(k => k.DersId == did);
        }

        return await q.OrderByDescending(k => k.Tarih).Take(s.Sinir).ToListAsync(ct);
    }
}
