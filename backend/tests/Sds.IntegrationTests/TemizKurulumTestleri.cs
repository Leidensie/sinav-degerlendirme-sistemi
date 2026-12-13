using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sds.Api.Tohumlama;
using Sds.Domain.Kurum;
using Sds.Infrastructure.Veritabani;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>GEREKSINIMLER-v2 §10: Tohumlama__DemoVeri kapalıyken yalnız iki başlangıç hesabı, demo verisi yok.</summary>
public class TemizKurulumTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private static string Ayar(string ad) => ApiFabrikasi.BaslangicAyarlari[$"Tohumlama:{ad}"];

    [Fact]
    public async Task Bos_veritabaninda_yalniz_dekanlik_ve_bolum_baskani_acilir_ve_ilk_giriste_sifre_degistirilir()
    {
        await VeriTohumlayici.CalistirAsync(Fabrika.Services);

        await using (var scope = Fabrika.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
            (await db.Kullanicilar.CountAsync()).Should().Be(2);
            (await db.Dersler.AnyAsync()).Should().BeFalse();
            (await db.AkademikDonemler.AnyAsync()).Should().BeFalse();
            (await db.Sinavlar.AnyAsync()).Should().BeFalse();
            (await db.Bolumler.Select(b => b.Ad).ToListAsync()).Should().Equal(VarsayilanKurum.BolumAdi);
        }

        var dekan = await GirisAsync(Ayar("DekanlikEposta"), Ayar("DekanlikSifre"));
        dekan.Kullanici.Roller.Should().Equal("Dekanlik");
        dekan.Kullanici.MustChangePassword.Should().BeTrue();
        (await Istemci(dekan.Token).GetAsync("/api/yonetim/sifre-talepleri?durum=Bekleyen")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var baskan = await GirisAsync(Ayar("BolumBaskaniEposta"), Ayar("BolumBaskaniSifre"));
        baskan.Kullanici.Roller.Should().Equal("BolumBaskani");
        baskan.Kullanici.MustChangePassword.Should().BeTrue();
        baskan.Kullanici.BolumAdi.Should().Be(VarsayilanKurum.BolumAdi);

        var degisti = await SifreDegistirAsync(dekan.Token, Ayar("DekanlikSifre"), "YeniDekanlik1");
        (await Istemci(degisti.Token).GetAsync("/api/yonetim/sifre-talepleri?durum=Bekleyen")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await GirisIstegiAsync("dekanlik@selcuk.edu.tr", "Dekanlik.2026!")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Kullanicisi_olan_veritabanina_hesap_eklenmez_ve_eksik_ayar_aranmaz()
    {
        await KullaniciEkleAsync("var.olan@selcuk.edu.tr", "Sifre12345");

        await using var scope = Fabrika.Services.CreateAsyncScope();
        await VeriTohumlayici.BaslangicHesaplariniEkleAsync(scope.ServiceProvider, new ConfigurationBuilder().Build());

        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        (await db.Kullanicilar.Select(k => k.Eposta).ToListAsync()).Should().Equal("var.olan@selcuk.edu.tr");
    }

    [Fact]
    public async Task Bos_veritabaninda_ayar_eksikse_aciklayici_hata_verir()
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var islem = () => VeriTohumlayici.BaslangicHesaplariniEkleAsync(scope.ServiceProvider, new ConfigurationBuilder().Build());

        (await islem.Should().ThrowAsync<InvalidOperationException>())
            .Which.Message.Should().Contain("Tohumlama__DekanlikEposta").And.Contain("Tohumlama__BolumBaskaniSifre");
    }
}

public class BaslangicHesaplariTestleri
{
    private static IConfiguration Ayarlar(params (string Anahtar, string Deger)[] degisiklikler)
    {
        var d = new Dictionary<string, string?>(ApiFabrikasi.BaslangicAyarlari.ToDictionary(x => x.Key, x => (string?)x.Value));
        foreach (var (a, v) in degisiklikler)
        {
            d[$"Tohumlama:{a}"] = v;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(d).Build();
    }

    [Fact]
    public void Eposta_normallestirilir_ad_ve_personel_no_istege_baglidir()
    {
        var hesaplar = BaslangicHesaplari.Oku(Ayarlar(("DekanlikEposta", "  Ilk.Dekanlik@Test.Local "), ("BolumBaskaniAdSoyad", "Prof. Dr. Örnek Başkan")));

        hesaplar.Should().HaveCount(2);
        hesaplar[0].Eposta.Should().Be("ilk.dekanlik@test.local");
        hesaplar[0].AdSoyad.Should().Be("Dekanlık");
        hesaplar[1].AdSoyad.Should().Be("Prof. Dr. Örnek Başkan");
        hesaplar[1].PersonelNo.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("Kisa.123", "en az 12 karakter")]
    [InlineData("YalnizHarflerdenOlusan", "rakam")]
    [InlineData("123456789012345", "harf")]
    public void Zayif_gecici_sifre_kabul_edilmez(string sifre, string beklenen)
    {
        var islem = () => BaslangicHesaplari.Oku(Ayarlar(("BolumBaskaniSifre", sifre)));
        islem.Should().Throw<InvalidOperationException>().WithMessage($"*Tohumlama__BolumBaskaniSifre*{beklenen}*");
    }

    [Fact]
    public void Gecersiz_ya_da_ayni_eposta_kabul_edilmez()
    {
        ((Action)(() => BaslangicHesaplari.Oku(Ayarlar(("DekanlikEposta", "dekanlik")))))
            .Should().Throw<InvalidOperationException>().WithMessage("*DekanlikEposta geçerli*");
        ((Action)(() => BaslangicHesaplari.Oku(Ayarlar(("BolumBaskaniEposta", "ILK.dekanlik@test.local")))))
            .Should().Throw<InvalidOperationException>().WithMessage("*farklı e-posta*");
    }
}
