using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Ayarlar;
using Sds.Domain.Dersler;
using Sds.Domain.IslemKayitlari;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.Domain.Notlandirma;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Raporlar;
using Sds.Domain.Sinavlar;

namespace Sds.Infrastructure.Veritabani;

public class SdsDbContext(DbContextOptions<SdsDbContext> options) : DbContext(options), IBirimIs
{
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Fakulte> Fakulteler => Set<Fakulte>();
    public DbSet<Bolum> Bolumler => Set<Bolum>();
    public DbSet<SifreSifirlamaTalebi> SifreSifirlamaTalepleri => Set<SifreSifirlamaTalebi>();
    public DbSet<GirisDenemesi> GirisDenemeleri => Set<GirisDenemesi>();
    public DbSet<AkademikDonem> AkademikDonemler => Set<AkademikDonem>();
    public DbSet<Ders> Dersler => Set<Ders>();
    public DbSet<Sinav> Sinavlar => Set<Sinav>();
    public DbSet<SistemAyari> SistemAyarlari => Set<SistemAyari>();
    public DbSet<OgrenmeCiktisi> OgrenmeCiktilari => Set<OgrenmeCiktisi>();
    public DbSet<DonemDegerlendirmesi> DonemDegerlendirmeleri => Set<DonemDegerlendirmesi>();
    public DbSet<IslemKaydi> IslemKayitlari => Set<IslemKaydi>();
    public DbSet<RaporGonderimi> RaporGonderimleri => Set<RaporGonderimi>();

    /// <summary>
    /// Tekillik ihlali (örn. aynı anda iki istekle aynı dönemde aynı kodlu ders) 500 yerine kullanıcıya gösterilebilir
    /// bir iş kuralı hatasına çevrilir; servisler bu durumları önceden zaten denetler.
    /// </summary>
    public async Task KaydetAsync(CancellationToken ct = default)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new IsKuraliHatasi("Bu kayıt zaten var; aynı anda başka bir işlem yapılmış olabilir. Sayfayı yenileyip tekrar deneyin.");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SdsDbContext).Assembly);
    }
}
