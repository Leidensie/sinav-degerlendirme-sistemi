using Microsoft.Extensions.DependencyInjection;
using Sds.Application.Auth;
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
        return services;
    }
}
