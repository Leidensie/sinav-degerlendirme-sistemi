using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

public class AkademikDonemYapilandirmasi : IEntityTypeConfiguration<AkademikDonem>
{
    public void Configure(EntityTypeBuilder<AkademikDonem> b)
    {
        b.ToTable("akademik_donemler");
        b.HasKey(d => d.Id);
        b.Property(d => d.Yil).HasMaxLength(9).IsRequired();
        b.HasIndex(d => new { d.Yil, d.Donem }).IsUnique();
        b.Ignore(d => d.AkademikYil);
        b.Ignore(d => d.SaltOkunur);

    }
}

public class DersYapilandirmasi : IEntityTypeConfiguration<Ders>
{
    public void Configure(EntityTypeBuilder<Ders> b)
    {
        b.ToTable("dersler");
        b.HasKey(d => d.Id);
        b.Property(d => d.Kod).HasMaxLength(DersKodu.EnUzun).IsRequired();
        b.Property(d => d.Ad).HasMaxLength(Ders.AdEnUzun).IsRequired();
        b.Property(d => d.Kredi).HasPrecision(4, 1);
        b.Property(d => d.Akts).HasPrecision(4, 1);
        b.HasIndex(d => new { d.AkademikDonemId, d.Kod }).IsUnique();
        b.HasOne(d => d.AkademikDonem).WithMany().HasForeignKey(d => d.AkademikDonemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(d => d.OlusturanId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Bolum>().WithMany().HasForeignKey(d => d.BolumId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(d => d.BolumId);
        b.HasMany(d => d.Egitmenler).WithOne().HasForeignKey(e => e.DersId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(d => d.Egitmenler).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasMany(d => d.Yardimcilar).WithOne().HasForeignKey(y => y.DersId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(d => d.Yardimcilar).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class DersEgitmenYapilandirmasi : IEntityTypeConfiguration<DersEgitmen>
{
    public void Configure(EntityTypeBuilder<DersEgitmen> b)
    {
        b.ToTable("ders_egitmenleri");
        b.HasKey(e => new { e.DersId, e.KullaniciId });
        b.HasIndex(e => e.KullaniciId);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(e => e.KullaniciId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class DersYardimciYapilandirmasi : IEntityTypeConfiguration<DersYardimci>
{
    public void Configure(EntityTypeBuilder<DersYardimci> b)
    {
        b.ToTable("ders_yardimcilari");
        b.HasKey(y => new { y.DersId, y.KullaniciId });
        b.HasIndex(y => y.KullaniciId);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(y => y.KullaniciId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(y => y.AtayanId).OnDelete(DeleteBehavior.Restrict);
    }
}
