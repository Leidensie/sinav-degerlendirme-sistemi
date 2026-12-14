using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Sds.IntegrationTests.Altyapi;

/// <summary>
/// Testler için API'yi ayağa kaldırır. Veritabanı her test çalıştırmasında Testcontainers ile açılan,
/// iş bitince silinen ayrı bir PostgreSQL'dir (<c>sds_test</c>); geliştirme veritabanına asla dokunulmaz.
/// </summary>
public class ApiFabrikasi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _veritabani = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("sds_test")
        .Build();

    public AyarlanabilirSaat Saat { get; } = new();

    /// <summary>Gerçek Gemini yerine; testler gerçek API'yi asla çağırmaz.</summary>
    public SahteYapayZeka YapayZeka { get; } = new();

    /// <summary>Bologna sitesi yerine (testler gerçek siteyi çağırmaz).</summary>
    public SahteBolognaKaynagi Bologna { get; } = new();

    public string BaglantiDizesi => _veritabani.GetConnectionString();

    /// <summary>Temiz kurulumun başlangıç hesabı ayarları (yalnız testler için uydurma değerler).</summary>
    public static readonly IReadOnlyDictionary<string, string> BaslangicAyarlari = new Dictionary<string, string>
    {
        ["Tohumlama:DekanlikEposta"] = "ilk.dekanlik@test.local",
        ["Tohumlama:DekanlikSifre"] = "IlkDekanlik.2026",
        ["Tohumlama:BolumBaskaniEposta"] = "ilk.baskan@test.local",
        ["Tohumlama:BolumBaskaniSifre"] = "IlkBaskan.2026x",
    };

    public async Task InitializeAsync()
    {
        await _veritabani.StartAsync();

        // Program.cs yapılandırmayı Build()'den önce okuduğu için ortam değişkenleriyle veriyoruz.
        // EnvDosyasi var olan değişkenleri ezmediğinden kökteki .env (geliştirme veritabanı) devreye giremez.
        Environment.SetEnvironmentVariable("ConnectionStrings__Varsayilan", BaglantiDizesi);
        Environment.SetEnvironmentVariable("Jwt__Anahtar", "entegrasyon-testi-icin-en-az-32-baytlik-anahtar");
        // Temiz kurulum kipi: açılışta boş veritabanına iki başlangıç hesabı yazılır (testler her seferinde tabloları boşaltır).
        Environment.SetEnvironmentVariable("Tohumlama__DemoVeri", "false");
        foreach (var (anahtar, deger) in BaslangicAyarlari)
        {
            Environment.SetEnvironmentVariable(anahtar.Replace(":", "__"), deger);
        }

        _ = Server; // API'yi başlat: migration'lar test veritabanına uygulanır.
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(s =>
        {
            s.Replace(ServiceDescriptor.Singleton<TimeProvider>(Saat));
            s.Replace(ServiceDescriptor.Singleton<Sds.Application.YapayZeka.IYapayZekaServisi>(YapayZeka));
            s.AddSingleton<Sds.Application.DersAktarimi.IDersVeriKaynagi>(Bologna);
        });
    }

    /// <summary>Migration geçmişi dışındaki tüm tabloları boşaltır.</summary>
    public async Task VeritabaniniTemizleAsync()
    {
        await using var baglanti = new NpgsqlConnection(BaglantiDizesi);
        await baglanti.OpenAsync();
        await using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            DO $$ DECLARE t text; BEGIN
              FOR t IN SELECT tablename FROM pg_tables
                       WHERE schemaname = 'public' AND tablename <> '__EFMigrationsHistory' LOOP
                EXECUTE format('TRUNCATE TABLE %I CASCADE', t);
              END LOOP;
            END $$;
            """;
        await komut.ExecuteNonQueryAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _veritabani.DisposeAsync();
    }
}

[CollectionDefinition(Ad)]
public class ApiKoleksiyonu : ICollectionFixture<ApiFabrikasi>
{
    public const string Ad = "Api";
}

/// <summary>Testlerde ileri sarılabilen saat. Token'lar gerçek saatle doğrulandığı için her test gerçek zamandan başlar.</summary>
public class AyarlanabilirSaat : TimeProvider
{
    private TimeSpan _fark;

    public void Sifirla() => _fark = TimeSpan.Zero;

    public void IleriSar(TimeSpan sure) => _fark += sure;

    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow + _fark;
}
