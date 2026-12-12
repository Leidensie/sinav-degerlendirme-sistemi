using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.IslemKayitlari;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

/// <summary>
/// İşlem kayıtları silinmez; kullanıcı ve ders için yabancı anahtar konmaz (ders silinse de kayıt ve kopyalanmış etiketi kalır).
/// </summary>
public class IslemKaydiYapilandirmasi : IEntityTypeConfiguration<IslemKaydi>
{
    public void Configure(EntityTypeBuilder<IslemKaydi> b)
    {
        b.ToTable("islem_kayitlari");
        b.HasKey(k => k.Id);
        b.Property(k => k.Id).ValueGeneratedNever();
        b.Property(k => k.KullaniciAdi).HasMaxLength(200);
        b.Property(k => k.Rol).HasMaxLength(100);
        b.Property(k => k.DersEtiketi).HasMaxLength(300);
        b.Property(k => k.Sinav).HasMaxLength(30);
        b.Property(k => k.Aciklama).HasMaxLength(IslemKaydi.AciklamaEnUzun);
        b.Property(k => k.Ayrinti).HasMaxLength(IslemKaydi.AyrintiEnUzun);
        b.HasIndex(k => k.Tarih);
        b.HasIndex(k => new { k.BolumId, k.Tarih });
        b.HasIndex(k => new { k.KullaniciId, k.Tarih });
        b.HasIndex(k => k.DersId);
    }
}
