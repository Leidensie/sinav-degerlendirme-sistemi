using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Notlandirma;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

public class DonemDegerlendirmesiYapilandirmasi : IEntityTypeConfiguration<DonemDegerlendirmesi>
{
    public void Configure(EntityTypeBuilder<DonemDegerlendirmesi> b)
    {
        b.ToTable("donem_degerlendirmeleri");
        b.HasKey(d => d.Id);
        b.Property(d => d.Id).ValueGeneratedNever();
        b.HasIndex(d => d.DersId).IsUnique();
        // Ders silinebiliyorsa (hiç sınavı yoksa) dönem kaydı da onunla silinir.
        b.HasOne<Ders>().WithMany().HasForeignKey(d => d.DersId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(d => d.KuralKopyalayanId).OnDelete(DeleteBehavior.Restrict);
        b.Property(d => d.Kurallar).JsonOlarak();
    }
}
