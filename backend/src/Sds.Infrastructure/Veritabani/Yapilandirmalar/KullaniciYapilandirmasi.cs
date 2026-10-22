using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.Kullanicilar;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

public class KullaniciYapilandirmasi : IEntityTypeConfiguration<Kullanici>
{
    public void Configure(EntityTypeBuilder<Kullanici> b)
    {
        b.ToTable("kullanicilar");
        b.HasKey(k => k.Id);
        b.Property(k => k.AdSoyad).HasMaxLength(200).IsRequired();
        b.Property(k => k.Eposta).HasMaxLength(256).IsRequired();
        b.HasIndex(k => k.Eposta).IsUnique();
        b.Property(k => k.PersonelNo).HasMaxLength(50).IsRequired();
        b.Property(k => k.Unvan).HasMaxLength(100);
        b.Property(k => k.SifreHash).IsRequired();
        b.Property(k => k.GuvenlikDamgasi).HasMaxLength(64).IsRequired();
    }
}
