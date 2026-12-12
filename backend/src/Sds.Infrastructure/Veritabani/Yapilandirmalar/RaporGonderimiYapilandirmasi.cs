using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.Dersler;
using Sds.Domain.Kurum;
using Sds.Domain.Raporlar;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

public class RaporGonderimiYapilandirmasi : IEntityTypeConfiguration<RaporGonderimi>
{
    public void Configure(EntityTypeBuilder<RaporGonderimi> b)
    {
        b.ToTable("rapor_gonderimleri");
        b.HasKey(r => r.Id);
        b.Property(r => r.Id).ValueGeneratedNever();
        // Ders başına tür (+ sınav türü) için tek kayıt; dönem değerlendirmesinde sınav türü boş (NULLS NOT DISTINCT).
        b.HasIndex(r => new { r.DersId, r.Tur, r.SinavTuru }).IsUnique().AreNullsDistinct(false);
        b.HasIndex(r => new { r.BolumId, r.Durum });
        b.HasOne<Ders>().WithMany().HasForeignKey(r => r.DersId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Bolum>().WithMany().HasForeignKey(r => r.BolumId).OnDelete(DeleteBehavior.Restrict);
        b.Property(r => r.RevizyonAciklamasi).HasMaxLength(RaporGonderimi.AciklamaEnUzun);
        b.HasMany(r => r.Gecmis).WithOne().HasForeignKey(g => g.RaporId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(r => r.Gecmis).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class RaporDurumKaydiYapilandirmasi : IEntityTypeConfiguration<RaporDurumKaydi>
{
    public void Configure(EntityTypeBuilder<RaporDurumKaydi> b)
    {
        b.ToTable("rapor_durum_gecmisi");
        b.HasKey(g => g.Id);
        b.Property(g => g.Id).ValueGeneratedNever();
        b.Property(g => g.KullaniciAdi).HasMaxLength(200);
        b.Property(g => g.Aciklama).HasMaxLength(RaporGonderimi.AciklamaEnUzun);
    }
}
