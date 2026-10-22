using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.Kullanicilar;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

public class GirisDenemesiYapilandirmasi : IEntityTypeConfiguration<GirisDenemesi>
{
    public void Configure(EntityTypeBuilder<GirisDenemesi> b)
    {
        b.ToTable("giris_denemeleri");
        b.HasKey(d => d.Eposta);
        b.Property(d => d.Eposta).HasMaxLength(256);
    }
}
