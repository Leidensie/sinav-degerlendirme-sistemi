using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Application.IslemKayitlari;
using Sds.Domain.IslemKayitlari;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>İşlem kayıtları (GEREKSINIMLER-v2 §3): neyin kaydedildiği, kimin ne gördüğü ve Excel.</summary>
public class IslemKayitlariTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private const string Sifre = "Sifre12345";

    [Fact]
    public void Her_degistirme_ucu_islem_kaydi_icin_isaretlidir()
    {
        var eksik = typeof(IslemKaydiFiltresi).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes().Any(a => a is HttpPostAttribute or HttpPutAttribute or HttpDeleteAttribute or HttpPatchAttribute))
            .Where(m => m.GetCustomAttribute<IslemAttribute>() is null && m.GetCustomAttribute<IslemKaydiYokAttribute>() is null)
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}")
            .ToList();

        eksik.Should().BeEmpty("veri değiştiren her uç ya kaydedilmeli ya da gerekçesiyle hariç tutulmalı");
    }

    [Fact]
    public async Task Kayitlar_rol_kapsamina_gore_gorunur_ve_excel_iner()
    {
        var bolumA = VarsayilanKurum.BolumId;
        var bolumB = await BolumEkleAsync("Elektrik-Elektronik Mühendisliği");
        await KullaniciEkleAsync("dekan@selcuk.edu.tr", Sifre, Rol.Dekanlik);
        await KullaniciEkleAsync("baskanA@selcuk.edu.tr", Sifre, Rol.BolumBaskani, bolumId: bolumA);
        await KullaniciEkleAsync("baskanB@selcuk.edu.tr", Sifre, Rol.BolumBaskani, bolumId: bolumB);
        var hocaA = (await KullaniciEkleAsync("hocaA@selcuk.edu.tr", Sifre, bolumId: bolumA)).Id;
        var hoca2 = (await KullaniciEkleAsync("hoca2@selcuk.edu.tr", Sifre, bolumId: bolumA)).Id;
        var yardimci = (await KullaniciEkleAsync("yardimci@selcuk.edu.tr", Sifre, Rol.Yardimci, bolumId: bolumA)).Id;
        var ders = await DersAcAsync(hocaA, "BIL301", bolumId: bolumA);
        var baskaDers = await DersAcAsync(hoca2, "BIL302", "Ağlar", bolumId: bolumA);

        var hoca = Istemci((await GirisAsync("hocaA@selcuk.edu.tr", Sifre)).Token);
        (await hoca.PostAsJsonAsync($"/api/dersler/{ders}/yardimcilar", new { kullaniciId = yardimci })).EnsureSuccessStatusCode();
        var y = Istemci((await GirisAsync("yardimci@selcuk.edu.tr", Sifre)).Token);
        (await y.PostAsJsonAsync($"/api/dersler/{ders}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" })).EnsureSuccessStatusCode();
        var h2 = Istemci((await GirisAsync("hoca2@selcuk.edu.tr", Sifre)).Token);
        (await h2.PostAsJsonAsync($"/api/dersler/{baskaDers}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" })).EnsureSuccessStatusCode();
        (await h2.PostAsync("/api/auth/cikis", null)).EnsureSuccessStatusCode();
        // Başarısız işlem kaydedilmez.
        (await y.PostAsJsonAsync($"/api/dersler/{ders}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" })).IsSuccessStatusCode.Should().BeFalse();

        var dekan = Istemci((await GirisAsync("dekan@selcuk.edu.tr", Sifre)).Token);
        var tumu = await Liste(dekan, "Fakulte");
        var olusturma = tumu.Kayitlar.Where(k => k.Tur == IslemTuru.SinavOlusturma).ToList();
        olusturma.Should().HaveCount(2);
        var yardimciKaydi = olusturma.Single(k => k.KullaniciId == yardimci);
        yardimciKaydi.Rol.Should().Be("Yardımcı Öğretim Elemanı", "yardımcının işlemi kendi kimliği ve o dersteki rolüyle yazılır");
        yardimciKaydi.DersEtiketi.Should().StartWith("BIL301");
        yardimciKaydi.Sinav.Should().Be("Vize");
        yardimciKaydi.Ayrinti.Should().Contain("CoktanSecmeli");
        tumu.Kayitlar.Should().Contain(k => k.Tur == IslemTuru.Giris && k.KullaniciId == hocaA && k.Ayrinti == null, "giriş isteğindeki şifre yazılmaz");
        tumu.Kayitlar.Should().Contain(k => k.Tur == IslemTuru.YardimciAtama && k.Rol == "Öğretim Elemanı");
        tumu.Kayitlar.Should().Contain(k => k.Tur == IslemTuru.Cikis && k.KullaniciId == hoca2);
        tumu.Kayitlar.Should().BeInDescendingOrder(k => k.Tarih);

        // Bölüm başkanı yalnız kendi bölümünü görür.
        var baskanA = Istemci((await GirisAsync("baskanA@selcuk.edu.tr", Sifre)).Token);
        (await Liste(baskanA, "Bolum")).Kayitlar.Where(k => k.Tur == IslemTuru.SinavOlusturma).Should().HaveCount(2);
        var baskanB = Istemci((await GirisAsync("baskanB@selcuk.edu.tr", Sifre)).Token);
        (await Liste(baskanB, "Bolum")).Kayitlar.Should().OnlyContain(k => k.KullaniciId != hocaA && k.KullaniciId != yardimci);

        // Öğretim elemanı: kendi + kendi dersindeki yardımcısı; başka hocanın kaydını görmez.
        var hocaninki = await Liste(hoca, "Kendi");
        hocaninki.Kayitlar.Select(k => k.KullaniciId).Distinct().Should().BeEquivalentTo(new Guid?[] { hocaA, yardimci });
        // Yardımcı yalnız kendi kayıtlarını görür.
        (await Liste(y, "Kendi")).Kayitlar.Should().OnlyContain(k => k.KullaniciId == yardimci);

        // Filtre: tür ve ders.
        var suzulmus = await Liste(dekan, $"Fakulte&tur={IslemTuru.SinavOlusturma}&dersId={ders}");
        suzulmus.Kayitlar.Should().ContainSingle().Which.KullaniciId.Should().Be(yardimci);

        // Yetkisiz kapsam 403.
        (await hoca.GetAsync("/api/islem-kayitlari?kapsam=Fakulte")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await hoca.GetAsync("/api/islem-kayitlari?kapsam=Bolum")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await baskanA.GetAsync("/api/islem-kayitlari?kapsam=Fakulte")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Excel: başlık + ekrandaki kayıtlar (bu arada başkanların girişleri de kaydedildi).
        var guncel = await Liste(dekan, "Fakulte");
        guncel.Kayitlar.Count(k => k.Tur == IslemTuru.Giris).Should().Be(tumu.Kayitlar.Count(k => k.Tur == IslemTuru.Giris) + 2);
        var excel = await dekan.GetAsync("/api/islem-kayitlari/excel?kapsam=Fakulte");
        excel.EnsureSuccessStatusCode();
        using var kitap = new XLWorkbook(await excel.Content.ReadAsStreamAsync());
        var sayfa = kitap.Worksheet("İşlem Kayıtları");
        sayfa.Cell(1, 2).GetString().Should().Be("Kullanıcı");
        sayfa.RowsUsed().Count().Should().Be(guncel.Kayitlar.Count + 1);
    }

    private static async Task<IslemKayitlariDto> Liste(HttpClient istemci, string kapsam) =>
        (await istemci.GetFromJsonAsync<IslemKayitlariDto>($"/api/islem-kayitlari?kapsam={kapsam}", JsonAyarlari.Api))!;
}
