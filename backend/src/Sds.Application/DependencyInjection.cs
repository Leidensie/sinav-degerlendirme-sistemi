using Microsoft.Extensions.DependencyInjection;
using Sds.Application.Analiz;
using Sds.Application.Auth;
using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Application.DonemDegerlendirme;
using Sds.Application.Eslestirme;
using Sds.Application.IslemKayitlari;
using Sds.Application.Kurum;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.Puanlama;
using Sds.Application.Raporlama;
using Sds.Application.Raporlar;
using Sds.Application.Sinavlar;
using Sds.Application.YapayZeka;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;

namespace Sds.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(GirisKilidiKurali.Varsayilan);
        services.AddScoped<AuthServisi>();
        services.AddScoped<SifreTalepServisi>();
        services.AddSingleton(AkademikTakvimKurali.Varsayilan);
        services.AddScoped<DersServisi>();
        services.AddScoped<SistemAyarlari>();
        services.AddScoped<AyarYonetimServisi>();
        services.AddSingleton<ISifreUretici, GeciciSifreUretici>();
        services.AddScoped<BolumServisi>();
        services.AddScoped<DersAktarimi.DersAktarimServisi>();
        services.AddScoped<DekanlikServisi>();
        services.AddScoped<SinavServisi>();
        services.AddScoped<SinavDosyaServisi>();
        services.AddScoped<CevapAnahtariServisi>();
        services.AddScoped<AcikUcluServisi>();
        services.AddScoped<EslestirmeServisi>();
        services.AddScoped<NotDuzenlemeServisi>();
        services.AddScoped<OgrenmeCiktisiServisi>();
        services.AddScoped<SinavAnalizServisi>();
        services.AddScoped<DonemDegerlendirmeServisi>();
        services.AddScoped<SinavFormuServisi>();
        services.AddScoped<IslemKaydiServisi>();
        services.AddScoped<IslemBaglami>();
        services.AddScoped<RaporGonderimServisi>();
        services.AddScoped<YapayZekaIslemServisi>();
        return services;
    }
}
