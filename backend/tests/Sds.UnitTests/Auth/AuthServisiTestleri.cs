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

    private AuthServisi Servis() => new(_a, _a, _a, GirisKilidiKurali.Varsayilan, _a, _a, _a, _a, _a.Saat);

    [Fact]
    public async Task Dogru_bilgilerle_giris_token_ve_kullanici_bilgisi_doner()
    {
        var k = _a.KullaniciEkle(rol: Rol.Dekanlik | Rol.OgretimElemani);

        var yanit = await Servis().GirisYapAsync(new GirisIstegi(" ALI@selcuk.edu.tr ", "baslangic1"));

        yanit.Token.Should().StartWith($"token:{k.Id}");
        yanit.Kullanici.Roller.Should().BeEquivalentTo("Dekanlik", "OgretimElemani");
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

        (await islem.Should().ThrowAsync<KimlikDogrulamaHatasi>()).WithMessage(AuthServisi.HataliGirisMesaji + "*");
    }

    [Fact]
    public async Task Pasif_kullanici_giris_yapamaz()
    {
        _a.KullaniciEkle().Pasiflestir();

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

    private Task<GirisYaniti> Giris(string sifre, string eposta = "ali@selcuk.edu.tr") =>
        Servis().GirisYapAsync(new GirisIstegi(eposta, sifre));

    [Fact]
    public async Task Hatali_giriste_kalan_deneme_hakki_soylenir()
    {
        _a.KullaniciEkle();

        var islem = () => Giris("yanlis");

        (await islem.Should().ThrowAsync<KimlikDogrulamaHatasi>()).WithMessage("*Kalan deneme hakkınız: 4.");
    }

    [Fact]
    public async Task Bes_hatali_denemeden_sonra_dogru_sifre_de_bes_dakika_reddedilir()
    {
        _a.KullaniciEkle();
        for (var i = 0; i < 4; i++)
        {
            await FluentActions.Awaiting(() => Giris("yanlis")).Should().ThrowAsync<KimlikDogrulamaHatasi>();
        }

        (await FluentActions.Awaiting(() => Giris("yanlis")).Should().ThrowAsync<GirisKilitliHatasi>())
            .WithMessage("Çok fazla hatalı giriş denemesi*5 dakika*");

        _a.Saat.Simdi = _a.Saat.Simdi.AddMinutes(4);
        var kilitli = await FluentActions.Awaiting(() => Giris("baslangic1")).Should().ThrowAsync<GirisKilitliHatasi>();
        kilitli.Which.KalanSure.Should().Be(TimeSpan.FromMinutes(1));
        kilitli.WithMessage("*Lütfen 1 dakika sonra tekrar deneyin.");

        _a.Saat.Simdi = _a.Saat.Simdi.AddMinutes(1);
        (await Giris("baslangic1")).Token.Should().NotBeEmpty();
        _a.Denemeler.Should().BeEmpty("başarılı giriş sayacı sıfırlar");
    }

    [Fact]
    public async Task Kayitli_olmayan_eposta_da_ayni_sekilde_kilitlenir()
    {
        for (var i = 0; i < 4; i++)
        {
            await FluentActions.Awaiting(() => Giris("x", "yok@selcuk.edu.tr")).Should().ThrowAsync<KimlikDogrulamaHatasi>();
        }

        await FluentActions.Awaiting(() => Giris("x", "yok@selcuk.edu.tr")).Should().ThrowAsync<GirisKilitliHatasi>();
    }

    [Fact]
    public async Task Kilit_e_postaya_ozeldir()
    {
        _a.KullaniciEkle();
        _a.KullaniciEkle("veli@selcuk.edu.tr");
        for (var i = 0; i < 5; i++)
        {
            await FluentActions.Awaiting(() => Giris("yanlis")).Should().ThrowAsync<Exception>();
        }

        (await Giris("baslangic1", " VELI@selcuk.edu.tr")).Kullanici.Eposta.Should().Be("veli@selcuk.edu.tr");
    }

    [Fact]
    public async Task Basarili_giris_onceki_hatali_denemeleri_sifirlar()
    {
        _a.KullaniciEkle();
        for (var i = 0; i < 4; i++)
        {
            await FluentActions.Awaiting(() => Giris("yanlis")).Should().ThrowAsync<KimlikDogrulamaHatasi>();
        }

        await Giris("baslangic1");

        (await FluentActions.Awaiting(() => Giris("yanlis")).Should().ThrowAsync<KimlikDogrulamaHatasi>())
            .WithMessage("*Kalan deneme hakkınız: 4.");
    }

    [Fact]
    public async Task Oturum_guncel_damgayla_gecerli_eski_damgayla_gecersizdir()
    {
        var k = _a.KullaniciEkle();
        var eskiDamga = k.GuvenlikDamgasi;

        (await Servis().OturumGecerliMiAsync(k.Id, eskiDamga)).Should().BeTrue();
        (await Servis().OturumGecerliMiAsync(k.Id, null)).Should().BeFalse();
        (await Servis().OturumGecerliMiAsync(Guid.NewGuid(), eskiDamga)).Should().BeFalse();

        await Servis().SifreDegistirAsync(k.Id, new SifreDegistirIstegi("baslangic1", "yeniSifre9"));

        (await Servis().OturumGecerliMiAsync(k.Id, eskiDamga)).Should().BeFalse();
        (await Servis().OturumGecerliMiAsync(k.Id, k.GuvenlikDamgasi)).Should().BeTrue();
    }

    [Fact]
    public async Task Pasiflesen_kullanicinin_oturumu_gecersizdir()
    {
        var k = _a.KullaniciEkle();
        var damga = k.GuvenlikDamgasi;

        k.Pasiflestir();

        (await Servis().OturumGecerliMiAsync(k.Id, damga)).Should().BeFalse();
        (await Servis().OturumGecerliMiAsync(k.Id, k.GuvenlikDamgasi)).Should().BeFalse();
    }
}
