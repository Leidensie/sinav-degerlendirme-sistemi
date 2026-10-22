using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure;

public static class DependencyInjection
{
    public const string BaglantiAdi = "Varsayilan";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var baglanti = configuration.GetConnectionString(BaglantiAdi)
            ?? throw new InvalidOperationException(
                $"'ConnectionStrings:{BaglantiAdi}' tanımlı değil. Kök dizindeki .env dosyasını kontrol edin (.env.example'a bakın).");

        services.AddDbContext<SdsDbContext>(o => o.UseNpgsql(baglanti));
        services.AddHealthChecks().AddDbContextCheck<SdsDbContext>("veritabani");

        return services;
    }
}
