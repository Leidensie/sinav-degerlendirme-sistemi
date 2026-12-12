using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;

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
        b.HasOne<Bolum>().WithMany().HasForeignKey(k => k.BolumId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class FakulteYapilandirmasi : IEntityTypeConfiguration<Fakulte>
{
    public void Configure(EntityTypeBuilder<Fakulte> b)
    {
        b.ToTable("fakulteler");
        b.HasKey(f => f.Id);
        b.Property(f => f.Ad).HasMaxLength(Fakulte.AdEnUzun).IsRequired();
    }
}

public class BolumYapilandirmasi : IEntityTypeConfiguration<Bolum>
{
    public void Configure(EntityTypeBuilder<Bolum> b)
    {
        b.ToTable("bolumler");
        b.HasKey(x => x.Id);
        b.Property(x => x.Ad).HasMaxLength(Bolum.AdEnUzun).IsRequired();
        b.HasOne<Fakulte>().WithMany().HasForeignKey(x => x.FakulteId).OnDelete(DeleteBehavior.Restrict);
    }
}
