using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.UnitTests.Kullanicilar;

public class KullaniciTestleri
{
    private static Kullanici Yeni(Rol roller = Rol.OgretimElemani) =>
        new("Deneme Hoca", " Deneme@Selcuk.edu.tr ", "123", null, roller, "hash");

    [Fact]
    public void Yeni_kullanici_aktif_ve_ilk_giriste_sifre_degistirmeli()
    {
        var k = Yeni();

        k.Aktif.Should().BeTrue();
        k.MustChangePassword.Should().BeTrue();
        k.Eposta.Should().Be("deneme@selcuk.edu.tr");
    }

    [Fact]
    public void Rolsuz_kullanici_olusturulamaz()
    {
        var islem = () => Yeni(Rol.Yok);
        islem.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Admin_ve_ogretim_uyesi_iki_role_de_sahiptir()
    {
        var k = Yeni(Rol.Dekanlik | Rol.OgretimElemani);

        k.RoluVar(Rol.Dekanlik).Should().BeTrue();
        k.RoluVar(Rol.OgretimElemani).Should().BeTrue();
        Yeni(Rol.Dekanlik).RoluVar(Rol.OgretimElemani).Should().BeFalse();
    }

    [Fact]
    public void Sifre_degistirince_bayrak_kalkar_sifirlaninca_geri_gelir()
    {
        var k = Yeni();

        k.SifreyiDegistir("yeni");
        k.MustChangePassword.Should().BeFalse();
        k.SifreHash.Should().Be("yeni");

        k.SifreyiSifirla("sifirlanan");
        k.MustChangePassword.Should().BeTrue();
        k.SifreHash.Should().Be("sifirlanan");
    }

    [Fact]
    public void Islenmis_talep_yeniden_islenemez()
    {
        var talep = new SifreSifirlamaTalebi(Guid.NewGuid(), DateTimeOffset.UtcNow);
        talep.Onayla(Guid.NewGuid(), DateTimeOffset.UtcNow);

        var islem = () => talep.Reddet(Guid.NewGuid(), DateTimeOffset.UtcNow);
        islem.Should().Throw<IsKuraliHatasi>();
        talep.Durum.Should().Be(TalepDurumu.Onaylanan);
    }
}

public class GuvenlikDamgasiTestleri
{
    private static Kullanici Yeni() => new("Deneme Hoca", "d@selcuk.edu.tr", "1", null, Rol.OgretimElemani, "hash");

    [Fact]
    public void Sifre_degisince_sifirlaninca_ve_pasiflesince_damga_degisir()
    {
        var k = Yeni();
        var damgalar = new List<string> { k.GuvenlikDamgasi };

        k.SifreyiDegistir("h1");
        damgalar.Add(k.GuvenlikDamgasi);
        k.SifreyiSifirla("h2");
        damgalar.Add(k.GuvenlikDamgasi);
        k.Pasiflestir();
        damgalar.Add(k.GuvenlikDamgasi);

        damgalar.Should().OnlyHaveUniqueItems().And.NotContain(string.Empty);
        k.Aktif.Should().BeFalse();
    }

    [Fact]
    public void Ilk_giris_zorunlulugu_istenirse_kapatilabilir()
    {
        new Kullanici("Demo", "demo@selcuk.edu.tr", "1", null, Rol.Dekanlik, "hash", sifreDegistirmeli: false)
            .MustChangePassword.Should().BeFalse();
    }
}
