using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.Kullanicilar;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

public class SifreSifirlamaTalebiYapilandirmasi : IEntityTypeConfiguration<SifreSifirlamaTalebi>
{
    public void Configure(EntityTypeBuilder<SifreSifirlamaTalebi> b)
    {
        b.ToTable("sifre_sifirlama_talepleri");
        b.HasKey(t => t.Id);
        b.HasOne(t => t.Kullanici).WithMany().HasForeignKey(t => t.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(t => t.IsleyenId).OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(t => new { t.Durum, t.Tarih });
    }
}
