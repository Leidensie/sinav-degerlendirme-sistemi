using FluentAssertions;
using Sds.Application.Auth;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Kullanicilar;
using Sds.UnitTests.Sahte;

namespace Sds.UnitTests.Auth;

public class AuthServisiTestleri
{
    private readonly SahteAltyapi _a = new();

    private AuthServisi Servis() => new(_a, _a, _a, _a, _a, _a.Saat);

    [Fact]
    public async Task Dogru_bilgilerle_giris_token_ve_kullanici_bilgisi_doner()
    {
        var k = _a.KullaniciEkle(rol: Rol.Admin | Rol.OgretimUyesi);

        var yanit = await Servis().GirisYapAsync(new GirisIstegi(" ALI@selcuk.edu.tr ", "baslangic1"));

        yanit.Token.Should().StartWith($"token:{k.Id}");
        yanit.Kullanici.Roller.Should().BeEquivalentTo("Admin", "OgretimUyesi");
        yanit.Kullanici.MustChangePassword.Should().BeTrue();
    }

    [Theory]
    [InlineData("ali@selcuk.edu.tr", "yanlis")]
    [InlineData("yok@selcuk.edu.tr", "baslangic1")]
    [InlineData("gecersiz", "baslangic1")]
    [InlineData("", "")]
    public async Task Hatali_bilgilerle_giris_ayni_mesajla_reddedilir(string eposta, string sifre)
    {
        _a.KullaniciEkle();

        var islem = () => Servis().GirisYapAsync(new GirisIstegi(eposta, sifre));

        (await islem.Should().ThrowAsync<KimlikDogrulamaHatasi>()).WithMessage(AuthServisi.HataliGirisMesaji);
    }

    [Fact]
    public async Task Pasif_kullanici_giris_yapamaz()
    {
        var k = _a.KullaniciEkle();
        typeof(Kullanici).GetProperty(nameof(Kullanici.Aktif))!.SetValue(k, false);

        var islem = () => Servis().GirisYapAsync(new GirisIstegi("ali@selcuk.edu.tr", "baslangic1"));

        (await islem.Should().ThrowAsync<KimlikDogrulamaHatasi>()).WithMessage("*pasif*");
    }

    [Fact]
    public async Task Sifre_degistirme_bayragi_kaldirir_ve_yeni_token_doner()
    {
        var k = _a.KullaniciEkle();

        var yanit = await Servis().SifreDegistirAsync(k.Id, new SifreDegistirIstegi("baslangic1", "yeniSifre9"));

        k.MustChangePassword.Should().BeFalse();
        k.SifreHash.Should().Be("hash:yeniSifre9");
        yanit.Kullanici.MustChangePassword.Should().BeFalse();
        yanit.Token.Should().EndWith(":False");
        _a.KaydetSayisi.Should().Be(1);
    }

    [Theory]
    [InlineData("yanlis", "yeniSifre9", "Mevcut şifre hatalı.")]
    [InlineData("baslangic1", "kisa", "*en az 8*")]
    [InlineData("baslangic1", "baslangic1", "*aynı olamaz*")]
    public async Task Gecersiz_sifre_degisikligi_reddedilir(string mevcut, string yeni, string mesaj)
    {
        var k = _a.KullaniciEkle();

        var islem = () => Servis().SifreDegistirAsync(k.Id, new SifreDegistirIstegi(mevcut, yeni));

        (await islem.Should().ThrowAsync<IsKuraliHatasi>()).WithMessage(mesaj);
        k.MustChangePassword.Should().BeTrue();
        _a.KaydetSayisi.Should().Be(0);
    }

    [Fact]
    public async Task Sifremi_unuttum_bekleyen_talep_olusturur_ikinci_kez_olusturmaz()
    {
        var k = _a.KullaniciEkle();

        await Servis().SifremiUnuttumAsync(new SifremiUnuttumIstegi("Ali@selcuk.edu.tr"));
        await Servis().SifremiUnuttumAsync(new SifremiUnuttumIstegi("ali@selcuk.edu.tr"));

        _a.Talepler.Should().ContainSingle()
            .Which.Should().Match<SifreSifirlamaTalebi>(t =>
                t.KullaniciId == k.Id && t.Durum == TalepDurumu.Bekleyen && t.Tarih == _a.Saat.Simdi);
    }

    [Fact]
    public async Task Bilinmeyen_eposta_icin_talep_sessizce_yok_sayilir()
    {
        await Servis().SifremiUnuttumAsync(new SifremiUnuttumIstegi("yok@selcuk.edu.tr"));

        _a.Talepler.Should().BeEmpty();
    }
}
