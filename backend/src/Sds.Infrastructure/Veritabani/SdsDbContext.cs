using Microsoft.EntityFrameworkCore;
using Sds.Application.Ortak;
using Sds.Domain.Kullanicilar;

namespace Sds.Infrastructure.Veritabani;

public class SdsDbContext(DbContextOptions<SdsDbContext> options) : DbContext(options), IBirimIs
{
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<SifreSifirlamaTalebi> SifreSifirlamaTalepleri => Set<SifreSifirlamaTalebi>();
    public DbSet<GirisDenemesi> GirisDenemeleri => Set<GirisDenemesi>();

    public Task KaydetAsync(CancellationToken ct = default) => SaveChangesAsync(ct);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SdsDbContext).Assembly);
    }
}
