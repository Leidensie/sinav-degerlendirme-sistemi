using Microsoft.EntityFrameworkCore;
using Sds.Application.Auth;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Domain.Kullanicilar;
using Sds.Infrastructure.Veritabani;

namespace Sds.Api.Tohumlama;

/// <summary>
/// Başlangıçta migration'ları uygular ve veritabanı boşsa demo hesaplarını ekler (GEREKSINIMLER §15).
/// Hesapların ilk şifresi sıfırlama kuralıyla aynıdır (e-posta @ öncesi + personel no + "*")
/// ve ilk girişte değiştirilmesi zorunludur.
/// </summary>
public static class VeriTohumlayici
{
    private static readonly (string AdSoyad, string Eposta, string PersonelNo, string? Unvan, Rol Roller)[] DemoHesaplar =
    [
        ("Sistem Yöneticisi", "admin@selcuk.edu.tr", "10001", null, Rol.Admin),
        ("Demo Yönetici Hoca", "yonetici.hoca@selcuk.edu.tr", "10002", "Doç. Dr.", Rol.Admin | Rol.OgretimUyesi),
        ("Demo Öğretim Üyesi", "hoca@selcuk.edu.tr", "10003", "Dr. Öğr. Üyesi", Rol.OgretimUyesi),
    ];

    public static async Task CalistirAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(VeriTohumlayici));

        await sp.GetRequiredService<SdsDbContext>().Database.MigrateAsync(ct);

        var kullanicilar = sp.GetRequiredService<IKullaniciDeposu>();
        if (await kullanicilar.HerhangiBiriVarMiAsync(ct))
        {
            return;
        }

        var hasher = sp.GetRequiredService<ISifreHasher>();
        foreach (var h in DemoHesaplar)
        {
            var sifre = SifreKurali.SifirlamaSifresi(h.Eposta, h.PersonelNo);
            kullanicilar.Ekle(new Kullanici(h.AdSoyad, h.Eposta, h.PersonelNo, h.Unvan, h.Roller, hasher.Hashle(sifre)));
            logger.LogInformation("Demo hesabı eklendi: {Eposta} (ilk şifre: {Sifre})", h.Eposta, sifre);
        }

        await sp.GetRequiredService<IBirimIs>().KaydetAsync(ct);
    }
}
