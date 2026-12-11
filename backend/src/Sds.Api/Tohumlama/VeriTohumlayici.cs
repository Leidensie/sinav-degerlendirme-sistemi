using Microsoft.EntityFrameworkCore;
using Sds.Application.Auth;
using Sds.Application.Ayarlar;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.Infrastructure.Veritabani;

namespace Sds.Api.Tohumlama;

/// <summary>
/// Başlangıçta migration'ları uygular, eksik yönetici ayarlarını varsayılanlarla yazar, fakülte/bölüm kaydı yoksa ekler ve
/// (<c>Tohumlama:DemoHesaplar</c> kapalı değilse) veritabanında hiç kullanıcı yoksa demo hesaplarını ekler. Demo hesaplarında ilk girişte
/// şifre değiştirme zorunlu değildir; bölüm başkanının ya da Dekanlığın açtığı gerçek hesaplarda zorunludur.
/// </summary>
public static class VeriTohumlayici
{
    /// <summary>Demo hesapları (GEREKSINIMLER-v2 §1): Dekanlık, bölüm başkanı (aynı zamanda öğretim elemanı), iki öğretim elemanı, bir yardımcı.</summary>
    public static readonly (string AdSoyad, string Eposta, string PersonelNo, string? Unvan, Rol Roller, string Sifre)[] DemoHesaplar =
    [
        ("Demo Dekanlık", "dekanlik@selcuk.edu.tr", "10001", "Prof. Dr.", Rol.Dekanlik, "Dekanlik.2026!"),
        ("Demo Bölüm Başkanı", "bolum.baskani@selcuk.edu.tr", "10002", "Prof. Dr.", Rol.BolumBaskani | Rol.OgretimElemani, "Baskan.2026!"),
        ("Demo Öğretim Elemanı", "hoca@selcuk.edu.tr", "10003", "Dr. Öğr. Üyesi", Rol.OgretimElemani, "Hoca.2026!"),
        ("Demo Öğretim Elemanı 2", "hoca2@selcuk.edu.tr", "10004", "Doç. Dr.", Rol.OgretimElemani, "Hoca2.2026!"),
        ("Demo Yardımcı", "yardimci@selcuk.edu.tr", "10005", "Arş. Gör.", Rol.Yardimci, "Yardimci.2026!"),
    ];

    public static async Task CalistirAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        var db = sp.GetRequiredService<SdsDbContext>();
        await db.Database.MigrateAsync(ct);
        await sp.GetRequiredService<SistemAyarlari>().VarsayilanlariEkleAsync(ct);
        await KurumuEkleAsync(db, ct);

        if (sp.GetRequiredService<IConfiguration>().GetValue("Tohumlama:DemoHesaplar", true))
        {
            await DemoHesaplariEkleAsync(sp, ct);
        }
    }

    /// <summary>Migration fakülte ve bölümü ekler; elle silinmişse yeniden ekler.</summary>
    private static async Task KurumuEkleAsync(SdsDbContext db, CancellationToken ct)
    {
        if (!await db.Fakulteler.AnyAsync(ct))
        {
            db.Fakulteler.Add(new Fakulte(VarsayilanKurum.FakulteAdi, VarsayilanKurum.FakulteId));
            if (!await db.Bolumler.AnyAsync(b => b.Id == VarsayilanKurum.BolumId, ct))
            {
                db.Bolumler.Add(new Bolum(VarsayilanKurum.FakulteId, VarsayilanKurum.BolumAdi, VarsayilanKurum.BolumId));
            }

            await db.SaveChangesAsync(ct);
        }
    }

    public static async Task DemoHesaplariEkleAsync(IServiceProvider sp, CancellationToken ct = default)
    {
        var kullanicilar = sp.GetRequiredService<IKullaniciDeposu>();
        if (await kullanicilar.HerhangiBiriVarMiAsync(ct))
        {
            return;
        }

        await KurumuEkleAsync(sp.GetRequiredService<SdsDbContext>(), ct);
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(VeriTohumlayici));
        var hasher = sp.GetRequiredService<ISifreHasher>();
        foreach (var h in DemoHesaplar)
        {
            kullanicilar.Ekle(new Kullanici(
                h.AdSoyad,
                h.Eposta,
                h.PersonelNo,
                h.Unvan,
                h.Roller,
                hasher.Hashle(h.Sifre),
                sifreDegistirmeli: false,
                bolumId: Kullanici.BolumGerekirMi(h.Roller) ? VarsayilanKurum.BolumId : null));
            logger.LogInformation("Demo hesabı eklendi: {Eposta}", h.Eposta);
        }

        await sp.GetRequiredService<IBirimIs>().KaydetAsync(ct);
    }
}
