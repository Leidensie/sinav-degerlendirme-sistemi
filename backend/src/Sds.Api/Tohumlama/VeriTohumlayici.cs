using Microsoft.EntityFrameworkCore;
using Sds.Application.Auth;
using Sds.Application.Ayarlar;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Domain.Kullanicilar;
using Sds.Infrastructure.Veritabani;

namespace Sds.Api.Tohumlama;

/// <summary>
/// Başlangıçta migration'ları uygular, eksik yönetici ayarlarını varsayılanlarla yazar ve (<c>Tohumlama:DemoHesaplar</c> kapalı değilse) veritabanı boşsa demo
/// hesaplarını ekler (GEREKSINIMLER §15). Demo hesaplarında ilk girişte şifre değiştirme zorunlu değildir;
/// yöneticinin eklediği gerçek kullanıcılarda zorunludur.
/// </summary>
public static class VeriTohumlayici
{
    public static readonly (string AdSoyad, string Eposta, string PersonelNo, string? Unvan, Rol Roller)[] DemoHesaplar =
    [
        ("Sistem Yöneticisi", "admin@selcuk.edu.tr", "10001", null, Rol.Admin),
        ("Demo Yönetici Hoca", "yonetici.hoca@selcuk.edu.tr", "10002", "Doç. Dr.", Rol.Admin | Rol.OgretimUyesi),
        ("Demo Öğretim Üyesi", "hoca@selcuk.edu.tr", "10003", "Dr. Öğr. Üyesi", Rol.OgretimUyesi),
    ];

    /// <summary>Demo şifresi, sıfırlama kuralıyla aynıdır (e-posta @ öncesi + personel no + "*"): admin10001* vb.</summary>
    public static string DemoSifresi(string eposta, string personelNo) => SifreKurali.SifirlamaSifresi(eposta, personelNo);

    public static async Task CalistirAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        await sp.GetRequiredService<SdsDbContext>().Database.MigrateAsync(ct);
        await sp.GetRequiredService<SistemAyarlari>().VarsayilanlariEkleAsync(ct);

        if (sp.GetRequiredService<IConfiguration>().GetValue("Tohumlama:DemoHesaplar", true))
        {
            await DemoHesaplariEkleAsync(sp, ct);
        }
    }

    public static async Task DemoHesaplariEkleAsync(IServiceProvider sp, CancellationToken ct = default)
    {
        var kullanicilar = sp.GetRequiredService<IKullaniciDeposu>();
        if (await kullanicilar.HerhangiBiriVarMiAsync(ct))
        {
            return;
        }

        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(VeriTohumlayici));
        var hasher = sp.GetRequiredService<ISifreHasher>();
        foreach (var h in DemoHesaplar)
        {
            var sifre = DemoSifresi(h.Eposta, h.PersonelNo);
            kullanicilar.Ekle(new Kullanici(
                h.AdSoyad, h.Eposta, h.PersonelNo, h.Unvan, h.Roller, hasher.Hashle(sifre), sifreDegistirmeli: false));
            logger.LogInformation("Demo hesabı eklendi: {Eposta} (şifre: {Sifre})", h.Eposta, sifre);
        }

        await sp.GetRequiredService<IBirimIs>().KaydetAsync(ct);
    }
}
