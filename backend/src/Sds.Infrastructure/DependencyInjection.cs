using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sds.Application.Analiz;
using Sds.Application.Auth;
using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Application.DonemDegerlendirme;
using Sds.Application.IslemKayitlari;
using Sds.Application.Kullanicilar;
using Sds.Application.Kurum;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.Optik;
using Sds.Application.Ortak;
using Sds.Application.PuanListesi;
using Sds.Application.Puanlama;
using Sds.Application.Raporlama;
using Sds.Application.Raporlar;
using Sds.Application.Sinavlar;
using Sds.Application.SinifListesi;
using Sds.Application.YapayZeka;
using Sds.Infrastructure.Bologna;
using Sds.Infrastructure.Depolar;
using Sds.Infrastructure.Dosyalar;
using Sds.Infrastructure.Kimlik;
using Sds.Infrastructure.Raporlar;
using Sds.Infrastructure.Veritabani;
using Sds.Infrastructure.YapayZeka;

namespace Sds.Infrastructure;

public static class DependencyInjection
{
    public const string BaglantiAdi = "Varsayilan";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Yapay zeka (GEREKSINIMLER-v2 §8): anahtar yalnız ortam değişkeninde; yoksa servis "yapılandırılmadı" der, manuel yollar çalışır.
        var bolum = configuration.GetSection("YapayZeka");
        var yapayZeka = new YapayZekaAyarlari
        {
            ApiKey = bolum["ApiKey"],
            Model = bolum["Model"],
            ApiUrl = bolum["ApiUrl"],
            ZamanAsimiSaniye = int.TryParse(bolum["ZamanAsimiSaniye"], out var sn) && sn > 0 ? sn : 120,
        };
        if (string.IsNullOrWhiteSpace(yapayZeka.ApiKey))
        {
            services.AddSingleton<IYapayZekaServisi, BosYapayZekaServisi>();
        }
        else
        {
            services.AddSingleton(yapayZeka);
            services.AddSingleton<IYapayZekaServisi>(sp => new GeminiYapayZekaServisi(
                new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, yapayZeka, sp.GetRequiredService<ILogger<GeminiYapayZekaServisi>>()));
        }

        var baglanti = configuration.GetConnectionString(BaglantiAdi)
            ?? throw new InvalidOperationException(
                $"'ConnectionStrings:{BaglantiAdi}' tanımlı değil. Kök dizindeki .env dosyasını kontrol edin (.env.example'a bakın).");

        baglanti = BaglantiDizesi.Normallestir(baglanti);
        services.AddDbContext<SdsDbContext>(o => o.UseNpgsql(baglanti));
        services.AddScoped<IBirimIs>(sp => sp.GetRequiredService<SdsDbContext>());
        services.AddHealthChecks().AddDbContextCheck<SdsDbContext>("veritabani");

        services.AddScoped<IKullaniciDeposu, KullaniciDeposu>();
        services.AddScoped<ISifreTalebiDeposu, SifreTalebiDeposu>();
        services.AddScoped<IGirisDenemesiDeposu, GirisDenemesiDeposu>();
        services.AddScoped<IKurumDeposu, KurumDeposu>();
        services.AddScoped<DersDeposu>();
        services.AddScoped<IDersDeposu>(sp => sp.GetRequiredService<DersDeposu>());
        services.AddScoped<IAkademikDonemDeposu>(sp => sp.GetRequiredService<DersDeposu>());
        services.AddScoped<SinavDeposu>();
        services.AddScoped<ISinavDeposu>(sp => sp.GetRequiredService<SinavDeposu>());
        services.AddScoped<IDersSinavSorgusu>(sp => sp.GetRequiredService<SinavDeposu>());
        services.AddScoped<ISistemAyariDeposu, SistemAyariDeposu>();
        services.AddScoped<IDonemDegerlendirmesiDeposu, DonemDegerlendirmesiDeposu>();
        services.AddScoped<IOgrenmeCiktisiDeposu, OgrenmeCiktisiDeposu>();
        services.AddScoped<IIslemKaydiDeposu, IslemKaydiDeposu>();
        services.AddScoped<IRaporGonderimiDeposu, RaporGonderimiDeposu>();
        services.AddScoped<IOgrenmeCiktisiKaynagi, SistemOgrenmeCiktisiKaynagi>();
        services.AddSingleton<ISifreHasher, SifreHasher>();

        services.AddSingleton<IOptikParser, OptikParser>();
        services.AddSingleton<ISinifListesiOkuyucu>(_ => new SinifListesiOkuyucu());
        services.AddSingleton<IPuanListesiOkuyucu, PuanListesiOkuyucu>();

        // Bölüm ders verisi: Excel şablonu ve Bologna sitesi (herkese açık sayfalar). Yeni kaynak = yeni bir IDersVeriKaynagi.
        services.AddSingleton<ExcelDersVeriKaynagi>();
        services.AddSingleton<Application.DersAktarimi.IDersVeriKaynagi>(sp => sp.GetRequiredService<ExcelDersVeriKaynagi>());
        var bolognaBolumu = configuration.GetSection("Bologna");
        var bologna = new BolognaAyarlari
        {
            TemelAdres = string.IsNullOrWhiteSpace(bolognaBolumu["TemelAdres"]) ? BolognaAyarlari.VarsayilanAdres : bolognaBolumu["TemelAdres"]!,
            EsZamanliIstek = int.TryParse(bolognaBolumu["EsZamanliIstek"], out var es) && es is > 0 and <= 3 ? es : 3,
            ZamanAsimiSaniye = int.TryParse(bolognaBolumu["ZamanAsimiSaniye"], out var za) && za > 0 ? za : 20,
            Programlar = bolognaBolumu.GetSection("Programlar").GetChildren()
                .Where(c => !string.IsNullOrWhiteSpace(c.Value)).ToDictionary(c => c.Key, c => c.Value!, StringComparer.OrdinalIgnoreCase),
        };
        services.AddSingleton(bologna);
        services.AddSingleton<Application.DersAktarimi.IDersVeriKaynagi>(sp => new BolognaWebDersVeriKaynagi(
            BolognaHttp(), bologna, sp.GetRequiredService<ILogger<BolognaWebDersVeriKaynagi>>()));
        services.AddSingleton<Application.DersAktarimi.IKaynakOkumaIsleri, Sds.Infrastructure.DersAktarimi.KaynakOkumaIsleri>();
        services.AddSingleton<Application.DersAktarimi.IDersVeriSablonu>(sp => sp.GetRequiredService<ExcelDersVeriKaynagi>());
        services.AddSingleton<Application.DersAktarimi.IGeciciSifreListesi, GeciciSifreListesiRaporu>();

        services.AddSingleton<IRaporOlusturucu<NotTablosuRaporVerisi>, NotTablosuRaporu>();
        services.AddSingleton<IRaporOlusturucu<EkNotSablonuVerisi>, EkNotSablonu>();
        services.AddSingleton<IRaporOlusturucu<IslemKayitlariExcelVerisi>, IslemKayitlariRaporu>();
        services.AddSingleton<IRaporOlusturucu<SinavAnalizRaporVerisi>, SinavAnalizRaporu>();
        services.AddSingleton<IRaporOlusturucu<AcikUcluAnalizRaporVerisi>, AcikUcluAnalizRaporu>();
        services.AddSingleton<IRaporOlusturucu<PuanSablonuVerisi>, PuanSablonu>();
        services.AddSingleton<IRaporOlusturucu<SinavFormuVerisi>, SinavFormuRaporu>();
        services.AddSingleton<IRaporOlusturucu<IokKagitVerisi>, IokKagitRaporu>();
        services.AddSingleton<IRaporOlusturucu<DonemExcelVerisi>, DonemExcelRaporu>();

        return services;
    }

    /// <summary>Bologna sitesi için HTTP istemcisi: zaman aşımı istek başına kaynakta; kişisel bilgi içermeyen genel bir User-Agent.</summary>
    private static HttpClient BolognaHttp()
    {
        var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SDS-DersAktarimi/1.0");
        return http;
    }
}
