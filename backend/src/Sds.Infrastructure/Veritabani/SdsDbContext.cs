using Microsoft.EntityFrameworkCore;

namespace Sds.Infrastructure.Veritabani;

public class SdsDbContext(DbContextOptions<SdsDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SdsDbContext).Assembly);
    }
}
