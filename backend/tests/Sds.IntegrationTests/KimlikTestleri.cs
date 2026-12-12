using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sds.Api.Tohumlama;
using Sds.Application.Auth;
using Sds.Application.Kullanicilar;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.Infrastructure.Veritabani;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

public class KimlikTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private const string Talepler = "/api/yonetim/sifre-talepleri?durum=Bekleyen";

    [Fact]
    public async Task Testler_gelistirme_veritabanini_degil_gecici_test_veritabanini_kullanir()
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();

        db.Database.GetDbConnection().Database.Should().Be("sds_test");
        db.Database.GetConnectionString().Should().Be(Fabrika.BaglantiDizesi);
    }

    [Fact]
    public async Task Saglik_ucu_anonim_200_doner_korumali_uclar_401()
    {
        (await Istemci().GetAsync("/api/saglik")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Istemci().GetAsync("/api/auth/ben")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Istemci().GetAsync(Talepler)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Demo_hesaplari_ilk_giriste_sifre_degistirmek_zorunda_degildir()
    {
        await using (var scope = Fabrika.Services.CreateAsyncScope())
        {
            await VeriTohumlayici.DemoHesaplariEkleAsync(scope.ServiceProvider);
        }

        foreach (var h in VeriTohumlayici.DemoHesaplar)
        {
            var yanit = await GirisAsync(h.Eposta, h.Sifre);
            yanit.Kullanici.MustChangePassword.Should().BeFalse(h.Eposta);
            yanit.Kullanici.Roller.Should().BeEquivalentTo(KullaniciBilgisi.RolAdlari(h.Roller));
            if (h.Roller != Rol.Dekanlik)
            {
                yanit.Kullanici.BolumAdi.Should().Be(VarsayilanKurum.BolumAdi, h.Eposta);
            }
        }

        var dekan = await GirisAsync("dekanlik@selcuk.edu.tr", "Dekanlik.2026!");
        (await Istemci(dekan.Token).GetAsync(Talepler)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Yeni_eklenen_kullanici_sifresini_degistirmeden_yalnizca_sifre_uclarina_erisebilir()
    {
        await KullaniciEkleAsync("yeni@selcuk.edu.tr", "Baslangic1", Rol.Dekanlik, sifreDegistirmeli: true);

        var giris = await GirisAsync("yeni@selcuk.edu.tr", "Baslangic1");
        giris.Kullanici.MustChangePassword.Should().BeTrue();
        (await Istemci(giris.Token).GetAsync("/api/auth/ben")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Istemci(giris.Token).GetAsync(Talepler)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var degisti = await SifreDegistirAsync(giris.Token, "Baslangic1", "YeniSifre1");
        degisti.Kullanici.MustChangePassword.Should().BeFalse();
        (await Istemci(degisti.Token).GetAsync(Talepler)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ogretim_uyesi_yonetim_uclarina_erisemez()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        var giris = await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1");

        (await Istemci(giris.Token).GetAsync(Talepler)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Sifre_degisince_eski_token_gecersiz_olur()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        var eski = await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        var digerOturum = await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1");

        var yeni = await SifreDegistirAsync(eski.Token, "HocaSifre1", "HocaSifre2");

        (await Istemci(eski.Token).GetAsync("/api/auth/ben")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Istemci(digerOturum.Token).GetAsync("/api/auth/ben")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Istemci(yeni.Token).GetAsync("/api/auth/ben")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sifre_sifirlaninca_eski_token_gecersiz_olur_ve_gecici_sifreyle_giris_zorunlu_degistirmeye_duser()
    {
        await KullaniciEkleAsync("baskan@selcuk.edu.tr", "Baskan123", Rol.BolumBaskani);
        await KullaniciEkleAsync("ali@selcuk.edu.tr", "AliSifre1");
        var baskan = await GirisAsync("baskan@selcuk.edu.tr", "Baskan123");
        var ali = await GirisAsync("ali@selcuk.edu.tr", "AliSifre1");
        var bolumTalepleri = $"/api/bolumler/{VarsayilanKurum.BolumId}/sifre-talepleri";

        (await Istemci().PostAsJsonAsync("/api/auth/sifremi-unuttum", new { eposta = "ali@selcuk.edu.tr" }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        var talepler = await Istemci(baskan.Token).GetFromJsonAsync<List<SifreTalebiDto>>($"{bolumTalepleri}?durum=Bekleyen", JsonAyarlari.Api);
        var onay = await (await Istemci(baskan.Token).PostAsync($"{bolumTalepleri}/{talepler!.Single().Id}/onayla", null))
            .Content.ReadFromJsonAsync<SifreTalebiOnayDto>(JsonAyarlari.Api);

        GeciciSifreKurali.GecerliMi(onay!.GeciciSifre).Should().BeTrue();
        onay.GeciciSifre.Should().NotContain("ali");
        (await Istemci(ali.Token).GetAsync("/api/auth/ben")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await GirisIstegiAsync("ali@selcuk.edu.tr", "AliSifre1")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await GirisAsync("ali@selcuk.edu.tr", onay.GeciciSifre)).Kullanici.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public async Task Pasiflesen_kullanicinin_tokeni_gecersiz_olur_ve_giris_yapamaz()
    {
        var k = await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        var giris = await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1");

        await KullaniciyiDegistirAsync(k.Id, x => x.Pasiflestir());

        (await Istemci(giris.Token).GetAsync("/api/auth/ben")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var tekrar = await GirisIstegiAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        tekrar.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Detay(tekrar)).Should().Contain("pasif");
    }

    [Fact]
    public async Task Bes_hatali_denemeden_sonra_giris_bes_dakika_kilitlenir()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");

        for (var kalan = 4; kalan >= 1; kalan--)
        {
            var hatali = await GirisIstegiAsync("hoca@selcuk.edu.tr", "yanlis");
            hatali.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await Detay(hatali)).Should().Be($"E-posta veya şifre hatalı. Kalan deneme hakkınız: {kalan}.");
        }

        var besinci = await GirisIstegiAsync("hoca@selcuk.edu.tr", "yanlis");
        besinci.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        besinci.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromMinutes(5));
        (await Detay(besinci)).Should().Be(
            "Çok fazla hatalı giriş denemesi yapıldı. Güvenliğiniz için bu e-posta adresiyle giriş 5 dakika süreyle engellendi. "
            + "Lütfen 5 dakika sonra tekrar deneyin.");

        Fabrika.Saat.IleriSar(TimeSpan.FromMinutes(4));
        var dogruSifreyle = await GirisIstegiAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        dogruSifreyle.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await Detay(dogruSifreyle)).Should().EndWith("Lütfen 1 dakika sonra tekrar deneyin.");

        Fabrika.Saat.IleriSar(TimeSpan.FromMinutes(1));
        (await GirisIstegiAsync("hoca@selcuk.edu.tr", "HocaSifre1")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Kilit_kayitli_olmayan_eposta_icin_de_ayni_davranir()
    {
        for (var i = 0; i < 4; i++)
        {
            (await GirisIstegiAsync("yok@selcuk.edu.tr", "x")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        (await GirisIstegiAsync("yok@selcuk.edu.tr", "x")).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Bilinmeyen_eposta_icin_sifre_talebi_olusmaz_ama_yanit_aynidir()
    {
        (await Istemci().PostAsJsonAsync("/api/auth/sifremi-unuttum", new { eposta = "yok@selcuk.edu.tr" }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        await using var scope = Fabrika.Services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<SdsDbContext>().SifreSifirlamaTalepleri.CountAsync()).Should().Be(0);
    }

    private async Task<GirisYaniti> SifreDegistirAsync(string token, string mevcut, string yeni)
    {
        var yanit = await Istemci(token).PostAsJsonAsync("/api/auth/sifre-degistir", new { mevcutSifre = mevcut, yeniSifre = yeni });
        yanit.EnsureSuccessStatusCode();
        return (await yanit.Content.ReadFromJsonAsync<GirisYaniti>(JsonAyarlari.Api))!;
    }

    private static async Task<string?> Detay(HttpResponseMessage yanit) =>
        (await yanit.Content.ReadFromJsonAsync<ProblemDetails>())?.Detail;
}
