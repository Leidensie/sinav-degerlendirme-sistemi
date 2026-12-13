using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Domain.Ayarlar;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

public class SinavYapilandirmasi : IEntityTypeConfiguration<Sinav>
{
    public void Configure(EntityTypeBuilder<Sinav> b)
    {
        b.ToTable("sinavlar");
        b.HasKey(s => s.Id);
        // Kimlik domain'de atanır; EF'in gezintiyle bulduğu yeni kaydı "var olan" sanıp UPDATE etmemesi için.
        b.Property(s => s.Id).ValueGeneratedNever();
        b.HasIndex(s => new { s.DersId, s.Tur }).IsUnique();
        b.HasOne<Ders>().WithMany().HasForeignKey(s => s.DersId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(s => s.OlusturanId).OnDelete(DeleteBehavior.Restrict);
        b.Property(s => s.OptikFormati).JsonOlarak();
        b.Ignore(s => s.OptikDosyasi);
        b.Ignore(s => s.SinifListeleri);
        b.Ignore(s => s.EtkinListe);
        b.Ignore(s => s.OgrenciOptikKayitlari);
        b.Ignore(s => s.CevapAnahtari);
        b.Ignore(s => s.AnahtarSatirlari);
        b.Ignore(s => s.NotOgrencileri);
        b.Ignore(s => s.SiraliKalemler);
        b.Ignore(s => s.SiraliCiktilar);
        b.Ignore(s => s.SoruTamPuanlari);
        b.Ignore(s => s.OnerilenAcikSoruSayisi);
        b.Property(s => s.AnalizKurallari).JsonOlarak();
        b.Property(s => s.HarfSemasi).JsonOlarak();
        b.Property(s => s.KitapcikMetinleri).JsonOlarak();
        b.Property(s => s.Degerlendirme).HasMaxLength(Sinav.DegerlendirmeEnUzun);

        b.HasMany(s => s.Dosyalar).WithOne().HasForeignKey(d => d.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.OptikKayitlari).WithOne().HasForeignKey(k => k.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.ListeOgrencileri).WithOne().HasForeignKey(o => o.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.Anahtarlar).WithOne().HasForeignKey(a => a.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.Ogrenciler).WithOne().HasForeignKey(o => o.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.EkNotKalemleri).WithOne().HasForeignKey(k => k.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.ElleDuzeltmeler).WithOne().HasForeignKey(d => d.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.KitapcikEslemeleri).WithOne().HasForeignKey(e => e.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.Ciktilar).WithOne().HasForeignKey(c => c.SinavId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(s => s.PuanKayitlari).WithOne().HasForeignKey(k => k.SinavId).OnDelete(DeleteBehavior.Cascade);
        foreach (var gezinti in new[]
                 {
                     nameof(Sinav.Dosyalar), nameof(Sinav.OptikKayitlari), nameof(Sinav.ListeOgrencileri), nameof(Sinav.Anahtarlar),
                     nameof(Sinav.Ogrenciler), nameof(Sinav.EkNotKalemleri), nameof(Sinav.ElleDuzeltmeler),
                     nameof(Sinav.KitapcikEslemeleri), nameof(Sinav.Ciktilar), nameof(Sinav.PuanKayitlari),
                 })
        {
            b.Navigation(gezinti).UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}

public class SinavDosyasiYapilandirmasi : IEntityTypeConfiguration<SinavDosyasi>
{
    public void Configure(EntityTypeBuilder<SinavDosyasi> b)
    {
        b.ToTable("sinav_dosyalari");
        b.HasKey(d => d.Id);
        // Kimlik domain'de atanır; EF'in gezintiyle bulduğu yeni kaydı "var olan" sanıp UPDATE etmemesi için.
        b.Property(d => d.Id).ValueGeneratedNever();
        b.HasIndex(d => new { d.SinavId, d.Tur, d.Sira }).IsUnique();
        b.Property(d => d.DosyaAdi).HasMaxLength(260).IsRequired();
        b.Property(d => d.Kodlama).HasMaxLength(40);
        b.Property(d => d.Hatalar).JsonOlarak();
        b.Property(d => d.Uyarilar).JsonOlarak();
        b.Property(d => d.HataliSatirlar).JsonOlarak();
        b.HasOne<Kullanici>().WithMany().HasForeignKey(d => d.YukleyenId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SinavDosyaIcerigiYapilandirmasi : IEntityTypeConfiguration<SinavDosyaIcerigi>
{
    public void Configure(EntityTypeBuilder<SinavDosyaIcerigi> b)
    {
        b.ToTable("sinav_dosya_icerikleri");
        b.HasKey(i => i.DosyaId);
        b.HasOne<SinavDosyasi>().WithOne().HasForeignKey<SinavDosyaIcerigi>(i => i.DosyaId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SinavOptikKaydiYapilandirmasi : IEntityTypeConfiguration<SinavOptikKaydi>
{
    public void Configure(EntityTypeBuilder<SinavOptikKaydi> b)
    {
        b.ToTable("sinav_optik_kayitlari");
        b.HasKey(k => k.Id);
        // Kimlik domain'de atanır; EF'in gezintiyle bulduğu yeni kaydı "var olan" sanıp UPDATE etmemesi için.
        b.Property(k => k.Id).ValueGeneratedNever();
        b.HasIndex(k => new { k.SinavId, k.SatirNo }).IsUnique();
        b.Property(k => k.OgrenciNo).HasMaxLength(40).IsRequired();
        b.Property(k => k.AdSoyad).HasMaxLength(200).IsRequired();
        b.Property(k => k.Kitapcik).HasMaxLength(10);
        b.Property(k => k.SeciliKitapcik).HasMaxLength(1);
        b.Property(k => k.SinavTuruKodu).HasMaxLength(10);
        b.Property(k => k.Cevaplar).IsRequired();
    }
}

public class SinavListeOgrencisiYapilandirmasi : IEntityTypeConfiguration<SinavListeOgrencisi>
{
    public void Configure(EntityTypeBuilder<SinavListeOgrencisi> b)
    {
        b.ToTable("sinav_liste_ogrencileri");
        b.HasKey(o => o.Id);
        // Kimlik domain'de atanır; EF'in gezintiyle bulduğu yeni kaydı "var olan" sanıp UPDATE etmemesi için.
        b.Property(o => o.Id).ValueGeneratedNever();
        b.HasIndex(o => o.SinavId);
        b.Property(o => o.OgrenciNo).HasMaxLength(40).IsRequired();
        b.Property(o => o.AdSoyad).HasMaxLength(200).IsRequired();
    }
}

public class KitapcikAnahtariYapilandirmasi : IEntityTypeConfiguration<KitapcikAnahtari>
{
    public void Configure(EntityTypeBuilder<KitapcikAnahtari> b)
    {
        b.ToTable("sinav_cevap_anahtarlari");
        b.HasKey(a => new { a.SinavId, a.Kitapcik });
        b.Property(a => a.Kitapcik).HasMaxLength(1);
        b.Property(a => a.Sorular).JsonOlarak();
    }
}

public class SinavOgrencisiYapilandirmasi : IEntityTypeConfiguration<SinavOgrencisi>
{
    public void Configure(EntityTypeBuilder<SinavOgrencisi> b)
    {
        b.ToTable("sinav_ogrencileri");
        b.HasKey(o => o.Id);
        // Kimlik domain'de atanır; EF'in gezintiyle bulduğu yeni kaydı "var olan" sanıp UPDATE etmemesi için.
        b.Property(o => o.Id).ValueGeneratedNever();
        b.HasIndex(o => o.SinavId);
        b.Property(o => o.OgrenciNo).HasMaxLength(40).IsRequired();
        b.Property(o => o.AdSoyad).HasMaxLength(200).IsRequired();
        b.Property(o => o.Kitapcik).HasMaxLength(1);
        b.Property(o => o.SoruPuanlari).JsonOlarak();
    }
}

/// <summary>Açık uçlu sınavın taslak puanları; öğrenci numarasına bağlıdır (sınıf listesi değişse de korunur).</summary>
public class SinavPuanKaydiYapilandirmasi : IEntityTypeConfiguration<SinavPuanKaydi>
{
    public void Configure(EntityTypeBuilder<SinavPuanKaydi> b)
    {
        b.ToTable("sinav_puan_kayitlari");
        b.HasKey(k => new { k.SinavId, k.OgrenciNo });
        b.Property(k => k.OgrenciNo).HasMaxLength(40);
        b.Property(k => k.SoruPuanlari).JsonOlarak();
        b.Ignore(k => k.Puan);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(k => k.KullaniciId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Not düzenleme verileri öğrenci numarasına bağlıdır (sınav öğrencisine değil); eşleştirme yeniden kaydedilse de korunur.</summary>
public class EkNotKalemiYapilandirmasi : IEntityTypeConfiguration<EkNotKalemi>
{
    public void Configure(EntityTypeBuilder<EkNotKalemi> b)
    {
        b.ToTable("sinav_ek_not_kalemleri");
        b.HasKey(k => k.Id);
        // Kimlik domain'de atanır; EF'in gezintiyle bulduğu yeni kaydı "var olan" sanıp UPDATE etmemesi için.
        b.Property(k => k.Id).ValueGeneratedNever();
        b.HasIndex(k => k.SinavId);
        b.Property(k => k.Ad).HasMaxLength(EkNotKurali.AdEnFazla).IsRequired();
        b.HasOne<Kullanici>().WithMany().HasForeignKey(k => k.OlusturanId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(k => k.Degerler).WithOne().HasForeignKey(d => d.KalemId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(nameof(EkNotKalemi.Degerler)).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class OgrenciEkNotYapilandirmasi : IEntityTypeConfiguration<OgrenciEkNot>
{
    public void Configure(EntityTypeBuilder<OgrenciEkNot> b)
    {
        b.ToTable("sinav_ek_not_degerleri");
        b.HasKey(d => new { d.KalemId, d.OgrenciNo });
        b.Property(d => d.OgrenciNo).HasMaxLength(40);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(d => d.KullaniciId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ElleDuzeltmeYapilandirmasi : IEntityTypeConfiguration<ElleDuzeltme>
{
    public void Configure(EntityTypeBuilder<ElleDuzeltme> b)
    {
        b.ToTable("sinav_elle_duzeltmeler");
        b.HasKey(d => d.Id);
        // Kimlik domain'de atanır; EF'in gezintiyle bulduğu yeni kaydı "var olan" sanıp UPDATE etmemesi için.
        b.Property(d => d.Id).ValueGeneratedNever();
        b.HasIndex(d => new { d.SinavId, d.Sira }).IsUnique();
        b.Property(d => d.OgrenciNo).HasMaxLength(40).IsRequired();
        b.Property(d => d.Aciklama).HasMaxLength(500);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(d => d.KullaniciId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Ders kodu düzeyinde çıktı kataloğu; kimlik kalıcıdır, sınavlar metnin kendi kopyasını tutar.</summary>
public class OgrenmeCiktisiYapilandirmasi : IEntityTypeConfiguration<OgrenmeCiktisi>
{
    public void Configure(EntityTypeBuilder<OgrenmeCiktisi> b)
    {
        b.ToTable("ogrenme_ciktilari");
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).ValueGeneratedNever();
        b.HasIndex(c => c.DersKodu);
        b.Property(c => c.DersKodu).HasMaxLength(DersKodu.EnUzun).IsRequired();
        b.Property(c => c.Aciklama).HasMaxLength(CiktiMetni.EnFazla).IsRequired();
        b.Property(c => c.Surum).HasDefaultValue(1);
        b.HasOne<Kullanici>().WithMany().HasForeignKey(c => c.OlusturanId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SinavCiktisiYapilandirmasi : IEntityTypeConfiguration<SinavCiktisi>
{
    public void Configure(EntityTypeBuilder<SinavCiktisi> b)
    {
        b.ToTable("sinav_ciktilari");
        b.HasKey(c => c.Id);
        // Kimlik domain'de atanır; EF'in gezintiyle bulduğu yeni kaydı "var olan" sanıp UPDATE etmemesi için.
        b.Property(c => c.Id).ValueGeneratedNever();
        b.HasIndex(c => new { c.SinavId, c.OgrenmeCiktisiId }).IsUnique();
        b.HasIndex(c => c.OgrenmeCiktisiId);
        b.Property(c => c.Aciklama).HasMaxLength(CiktiMetni.EnFazla).IsRequired();
        b.Property(c => c.Sorular).JsonOlarak();
        b.Ignore(c => c.Kod);
        b.HasOne<OgrenmeCiktisi>().WithMany().HasForeignKey(c => c.OgrenmeCiktisiId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class KitapcikSoruEslemesiYapilandirmasi : IEntityTypeConfiguration<KitapcikSoruEslemesi>
{
    public void Configure(EntityTypeBuilder<KitapcikSoruEslemesi> b)
    {
        b.ToTable("sinav_kitapcik_eslemeleri");
        b.HasKey(e => new { e.SinavId, e.Kitapcik });
        b.Property(e => e.Kitapcik).HasMaxLength(1);
        b.Property(e => e.ASorulari).JsonOlarak();
        b.Property(e => e.SikEslemeleri).JsonOlarak();
    }
}

public class SistemAyariYapilandirmasi : IEntityTypeConfiguration<SistemAyari>
{
    public void Configure(EntityTypeBuilder<SistemAyari> b)
    {
        b.ToTable("sistem_ayarlari");
        b.HasKey(a => a.Anahtar);
        b.Property(a => a.Anahtar).HasMaxLength(100);
        b.Property(a => a.DegerJson).HasColumnType("jsonb").IsRequired();
    }
}
