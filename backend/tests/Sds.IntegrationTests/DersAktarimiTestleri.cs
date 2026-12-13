using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sds.Application.DersAktarimi;
using Sds.Domain.Dersler;
using Sds.Domain.IslemKayitlari;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.Infrastructure.Dosyalar;
using Sds.Infrastructure.Veritabani;
using Sds.IntegrationTests.Altyapi;
using Sds.OrnekVeri;

namespace Sds.IntegrationTests;

/// <summary>
/// Bölüm başkanının Bologna ders verisi aktarımı (GEREKSINIMLER-v2 §7): şablon, önizleme ve karşılaştırma, onayla uygulama (ders, çıktı,
/// hesap, atama), tek seferlik geçici şifre listesi; yalnız kendi bölümü.
/// </summary>
public class DersAktarimiTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private static readonly string Aktarim = $"/api/bolumler/{VarsayilanKurum.BolumId}/ders-aktarimi";
    private static readonly byte[] Ornek = ExcelDersVeriKaynagi.Yaz(OrnekDersVerisi.Olustur()).Icerik;

    private static MultipartFormDataContent Form(byte[] dosya, string? parmakIzi = null)
    {
        var form = new MultipartFormDataContent();
        var icerik = new ByteArrayContent(dosya);
        icerik.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(icerik, "dosya", "bologna.xlsx");
        form.Add(new StringContent("2026-2027"), "yil");
        if (parmakIzi is not null)
        {
            form.Add(new StringContent(parmakIzi), "parmakIzi");
        }

        return form;
    }

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        yanit.IsSuccessStatusCode.Should().BeTrue(await yanit.Content.ReadAsStringAsync());
        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    private async Task<HttpClient> BaskanAsync()
    {
        await KullaniciEkleAsync("baskan@selcuk.edu.tr", "Sifre12345", Rol.BolumBaskani | Rol.OgretimElemani);
        return Istemci((await GirisAsync("baskan@selcuk.edu.tr", "Sifre12345")).Token);
    }

    [Fact]
    public async Task Onizleme_karsilastirir_onayla_ders_cikti_hesap_ve_atamalar_uygulanir()
    {
        var baskan = await BaskanAsync();
        var hoca = await KullaniciEkleAsync("hoca@selcuk.edu.tr", "Sifre12345");
        await DersAcAsync(hoca.Id, "BIL301", "Veri Yapıları"); // 2026-2027 Güz açık; Bahar açılmamış

        var sablon = await baskan.GetAsync($"{Aktarim}/sablon");
        sablon.Content.Headers.ContentDisposition!.FileName.Should().Contain("Sablonu");

        var on = await OkuAsync<AktarimOnizlemesiDto>(await baskan.PostAsync($"{Aktarim}/onizleme", Form(Ornek)));

        on.Hatalar.Should().BeEmpty();
        on.Uygulanabilir.Should().BeTrue();
        on.Dersler.Single(d => d.Kod == "BIL301").Should().Match<DersSatiri>(d => d.Durum == DegisiklikDurumu.Degisen && d.Farklar.Any(f => f.StartsWith("Ad:")));
        on.Dersler.Where(d => d.Donem == Donem.Bahar).Should().OnlyContain(d => d.Durum == DegisiklikDurumu.Atlandi);
        on.Uyarilar.Should().ContainSingle(u => u.Contains("Bahar dönemi henüz açılmamış"));
        on.Sayilar.Dersler.Yeni.Should().Be(4, "MAT102, BIL303, BIL311, BIL401");
        on.Sayilar.Personel.Should().Be(new DurumSayilari(6, 1, 0, 1, 0), "hoca değişen (ad ve personel no), başkan kaynakta yok");
        (await Fabrika.Services.CreateAsyncScope().ServiceProvider.GetRequiredService<SdsDbContext>().Dersler.CountAsync())
            .Should().Be(1, "önizleme hiçbir şeyi değiştirmez");

        // Yanlış parmak izi (önizlemeden sonra değişmiş gibi) reddedilir.
        var eski = await baskan.PostAsync($"{Aktarim}/uygula", Form(Ornek, "ESKI"));
        eski.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await eski.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("Önizlemeden sonra");

        var sonuc = await OkuAsync<AktarimSonucuDto>(await baskan.PostAsync($"{Aktarim}/uygula", Form(Ornek, on.ParmakIzi)));

        sonuc.AcilanHesap.Should().Be(6);
        using var liste = new XLWorkbook(new MemoryStream(Convert.FromBase64String(sonuc.SifreListesi!)));
        var satirlar = liste.Worksheet(1).RowsUsed().Skip(3).Select(r => (Eposta: r.Cell(2).GetString(), Sifre: r.Cell(5).GetString())).ToList();
        satirlar.Should().HaveCount(6);
        satirlar.Should().OnlyContain(s => GeciciSifreKurali.GecerliMi(s.Sifre));
        var elif = satirlar.Single(s => s.Eposta == "elif.sahin@ornek.edu.tr");
        (await GirisAsync(elif.Eposta, elif.Sifre)).Kullanici.MustChangePassword.Should().BeTrue();

        await using (var scope = Fabrika.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
            var dersler = await db.Dersler.Include(d => d.Egitmenler).Include(d => d.Yardimcilar).ToListAsync();
            dersler.Select(d => d.Kod).Should().BeEquivalentTo("BIL301", "MAT102", "BIL303", "BIL311", "BIL401");
            var bil301 = dersler.Single(d => d.Kod == "BIL301");
            (bil301.Ad, bil301.Sinif, bil301.Akts).Should().Be(("Veri Yapıları ve Algoritmalar", (int?)3, (decimal?)5m));
            var bil303 = dersler.Single(d => d.Kod == "BIL303");
            var kisiler = await db.Kullanicilar.ToDictionaryAsync(k => k.Id, k => k.Eposta);
            bil303.Egitmenler.Select(e => kisiler[e.KullaniciId]).Should().Equal("elif.sahin@ornek.edu.tr");
            bil303.Yardimcilar.Select(y => kisiler[y.KullaniciId]).Should().Equal("zeynep.arslan@ornek.edu.tr");
            var ciktilar = await db.OgrenmeCiktilari.Where(c => c.DersKodu == "BIL301").OrderBy(c => c.Sira).ToListAsync();
            ciktilar.Select(c => c.Sira).Should().Equal(1, 2, 3);
            (await db.Kullanicilar.SingleAsync(k => k.Eposta == "hoca@selcuk.edu.tr")).AdSoyad.Should().Be("Demo Öğretim Elemanı");
            (await db.IslemKayitlari.Where(k => k.Tur == IslemTuru.DersAktarimi).ToListAsync())
                .Should().ContainSingle().Which.Aciklama.Should().Contain("hesap 6 açıldı");
        }

        // Aynı dosya ikinci kez: Güz için değişiklik yok, yalnız atlanan Bahar dersleri kalır.
        var ikinci = await OkuAsync<AktarimOnizlemesiDto>(await baskan.PostAsync($"{Aktarim}/onizleme", Form(Ornek)));
        ikinci.Uygulanabilir.Should().BeFalse();
        ikinci.Dersler.Where(d => d.Donem == Donem.Guz).Should().OnlyContain(d => d.Durum == DegisiklikDurumu.Ayni);
        (await baskan.PostAsync($"{Aktarim}/uygula", Form(Ornek, ikinci.ParmakIzi))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Hatali_dosya_uygulanamaz_baska_bolumdeki_kisi_degistirilemez()
    {
        var baskan = await BaskanAsync();
        await DersAcAsync((await KullaniciEkleAsync("x@selcuk.edu.tr", "Sifre12345")).Id, "BIL999");
        var diger = await BolumEkleAsync("Makine Mühendisliği");
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "Sifre12345", bolumId: diger);

        var on = await OkuAsync<AktarimOnizlemesiDto>(await baskan.PostAsync($"{Aktarim}/onizleme", Form(Ornek)));

        on.Uygulanabilir.Should().BeFalse();
        on.Hatalar.Should().Contain(h => h.Sayfa == "Personel" && h.Mesaj.Contains("hoca@selcuk.edu.tr başka bir bölüme"));
        on.Dersler.Should().Contain(d => d.Kod == "BIL999" && d.Durum == DegisiklikDurumu.KaynaktaYok);
        var uygula = await baskan.PostAsync($"{Aktarim}/uygula", Form(Ornek, on.ParmakIzi));
        uygula.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await uygula.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("hata var");
    }

    [Fact]
    public async Task Yalniz_kendi_bolumunun_baskani_aktarabilir()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "Sifre12345");
        var hoca = Istemci((await GirisAsync("hoca@selcuk.edu.tr", "Sifre12345")).Token);
        var diger = await BolumEkleAsync("Makine Mühendisliği");
        await KullaniciEkleAsync("baskan2@selcuk.edu.tr", "Sifre12345", Rol.BolumBaskani, bolumId: diger);
        var digerBaskan = Istemci((await GirisAsync("baskan2@selcuk.edu.tr", "Sifre12345")).Token);

        (await hoca.PostAsync($"{Aktarim}/onizleme", Form(Ornek))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await digerBaskan.PostAsync($"{Aktarim}/onizleme", Form(Ornek))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await digerBaskan.GetAsync($"{Aktarim}/sablon")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
