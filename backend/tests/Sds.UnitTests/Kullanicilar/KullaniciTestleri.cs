using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.UnitTests.Kullanicilar;

public class KullaniciTestleri
{
    private static Kullanici Yeni(Rol roller = Rol.OgretimUyesi) =>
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
        var k = Yeni(Rol.Admin | Rol.OgretimUyesi);

        k.RoluVar(Rol.Admin).Should().BeTrue();
        k.RoluVar(Rol.OgretimUyesi).Should().BeTrue();
        Yeni(Rol.Admin).RoluVar(Rol.OgretimUyesi).Should().BeFalse();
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
