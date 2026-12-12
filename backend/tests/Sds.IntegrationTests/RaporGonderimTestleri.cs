using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Sds.Application.IslemKayitlari;
using Sds.Application.Raporlar;
using Sds.Domain.Dersler;
using Sds.Domain.IslemKayitlari;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.Domain.Raporlar;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>Raporların bölüm başkanlığına gönderilmesi (GEREKSINIMLER-v2 §4).</summary>
public class RaporGonderimTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private const string Sifre = "Sifre12345";

    private static async Task<T> Oku<T>(HttpResponseMessage yanit)
    {
        yanit.IsSuccessStatusCode.Should().BeTrue(await yanit.Content.ReadAsStringAsync());
        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    private static byte[] Liste(params (string No, decimal Puan)[] satirlar)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Liste");
        string[] basliklar = ["SIRA", "OGRENCINO", "AD", "SOYAD", "SINAVNOTU"];
        for (var i = 0; i < basliklar.Length; i++)
        {
            s.Cell(1, i + 1).Value = basliklar[i];
        }

        for (var i = 0; i < satirlar.Length; i++)
        {
            s.Cell(i + 2, 1).Value = i + 1;
            s.Cell(i + 2, 2).Value = satirlar[i].No;
            s.Cell(i + 2, 3).Value = "Ad" + i;
            s.Cell(i + 2, 4).Value = "Soyad" + i;
            s.Cell(i + 2, 5).Value = satirlar[i].Puan;
        }

        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return akis.ToArray();
    }

    private static async Task SinavGirAsync(HttpClient hoca, Guid ders, string tur)
    {
        var sinav = $"/api/dersler/{ders}/sinavlar/{tur}";
        (await hoca.PostAsJsonAsync($"/api/dersler/{ders}/sinavlar", new { tur, format = "AcikUclu" })).EnsureSuccessStatusCode();
        using var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(Liste(("240000001", 50), ("240000002", 80)));
        form.Add(dosya, "dosya", "liste.xlsx");
        (await hoca.PostAsync($"{sinav}/dosyalar/sinif-listesi", form)).EnsureSuccessStatusCode();
        (await hoca.PutAsJsonAsync($"{sinav}/acik-uclu/soru-yapisi", new { soruSayisi = 1, maksPuan = 100, dinamikPuan = true })).EnsureSuccessStatusCode();
        (await hoca.PostAsync($"{sinav}/acik-uclu/puanlar/tamamla", null)).EnsureSuccessStatusCode();
        (await hoca.PostAsync($"{sinav}/not-duzenleme/tamamla", null)).EnsureSuccessStatusCode();
        (await hoca.PutAsJsonAsync($"{sinav}/ogrenme-ciktilari", new
        {
            ciktilar = new[] { new { ogrenmeCiktisiId = (Guid?)null, aciklama = "Problemi modeller", sorular = new[] { 1 } } },
        })).EnsureSuccessStatusCode();
        (await hoca.PostAsync($"{sinav}/ogrenme-ciktilari/tamamla", null)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Gonderim_revizyon_ve_degisince_taslaga_donus()
    {
        var bolumA = VarsayilanKurum.BolumId;
        var bolumB = await BolumEkleAsync("Elektrik-Elektronik Mühendisliği");
        await KullaniciEkleAsync("dekan@selcuk.edu.tr", Sifre, Rol.Dekanlik);
        await KullaniciEkleAsync("baskanA@selcuk.edu.tr", Sifre, Rol.BolumBaskani, bolumId: bolumA);
        await KullaniciEkleAsync("baskanB@selcuk.edu.tr", Sifre, Rol.BolumBaskani, bolumId: bolumB);
        var hocaId = (await KullaniciEkleAsync("hoca@selcuk.edu.tr", Sifre, bolumId: bolumA)).Id;
        var yardimciId = (await KullaniciEkleAsync("yardimci@selcuk.edu.tr", Sifre, Rol.Yardimci, bolumId: bolumA)).Id;
        var ders = await DersAcAsync(hocaId, bolumId: bolumA);
        var hoca = Istemci((await GirisAsync("hoca@selcuk.edu.tr", Sifre)).Token);
        (await hoca.PostAsJsonAsync($"/api/dersler/{ders}/yardimcilar", new { kullaniciId = yardimciId })).EnsureSuccessStatusCode();
        var yardimci = Istemci((await GirisAsync("yardimci@selcuk.edu.tr", Sifre)).Token);
        var baskanA = Istemci((await GirisAsync("baskanA@selcuk.edu.tr", Sifre)).Token);
        var baskanB = Istemci((await GirisAsync("baskanB@selcuk.edu.tr", Sifre)).Token);
        var dekan = Istemci((await GirisAsync("dekan@selcuk.edu.tr", Sifre)).Token);
        var raporlar = $"/api/dersler/{ders}/raporlar";

        // Tamamlanmamış sınavın raporu gönderilemez.
        (await hoca.PostAsJsonAsync($"/api/dersler/{ders}/sinavlar", new { tur = "Vize", format = "AcikUclu" })).EnsureSuccessStatusCode();
        (await hoca.PostAsJsonAsync($"{raporlar}/gonder", new { tur = "SinavAnalizi", sinavTuru = "Vize" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await hoca.DeleteAsync($"/api/dersler/{ders}/sinavlar/Vize")).EnsureSuccessStatusCode();
        await SinavGirAsync(hoca, ders, "Vize");

        var durumlar = await Oku<List<RaporDurumuDto>>(await hoca.GetAsync(raporlar));
        durumlar.Select(d => (d.Tur, d.SinavTuru)).Should().Equal((RaporTuru.SinavAnalizi, SinavTuru.Vize), (RaporTuru.DonemDegerlendirmesi, (SinavTuru?)null));
        durumlar[0].GonderilemezNedeni.Should().BeNull();
        durumlar[1].GonderilemezNedeni.Should().NotBeNull("dönem için iki sınav gerekir");

        // Gönderilmeden başkan dersi ve analizi göremez; yardımcı gönderemez.
        (await baskanA.GetAsync($"/api/dersler/{ders}/sinavlar/Vize/acik-uclu/analiz")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await yardimci.PostAsJsonAsync($"{raporlar}/gonder", new { tur = "SinavAnalizi", sinavTuru = "Vize" })).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var gonderilen = await Oku<RaporDurumuDto>(await hoca.PostAsJsonAsync($"{raporlar}/gonder", new { tur = "SinavAnalizi", sinavTuru = "Vize" }));
        gonderilen.Durum.Should().Be(RaporDurumu.Gonderildi);
        (await hoca.PostAsJsonAsync($"{raporlar}/gonder", new { tur = "SinavAnalizi", sinavTuru = "Vize" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Başkan A görür ve salt okunur açar; sihirbaz verisi ve yazma kapalı. Başkan B görmez. Dekanlık görür.
        var listeA = await Oku<List<GonderilenRaporDto>>(await baskanA.GetAsync($"/api/bolumler/{bolumA}/raporlar"));
        listeA.Should().ContainSingle().Which.GonderenAdi.Should().NotBeEmpty();
        (await baskanA.GetAsync($"/api/dersler/{ders}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await baskanA.GetAsync($"/api/dersler/{ders}/sinavlar/Vize/acik-uclu/analiz")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await baskanA.GetAsync($"/api/dersler/{ders}/sinavlar/Vize/analiz/resmi-form")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await baskanA.GetAsync($"/api/dersler/{ders}/sinavlar/Vize/not-duzenleme")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await baskanA.GetAsync($"/api/dersler/{ders}/donem-degerlendirme")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await baskanA.PostAsync($"/api/dersler/{ders}/sinavlar/Vize/not-duzenleme/tamamla", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Oku<List<GonderilenRaporDto>>(await baskanB.GetAsync($"/api/bolumler/{bolumB}/raporlar"))).Should().BeEmpty();
        (await baskanB.GetAsync($"/api/dersler/{ders}/sinavlar/Vize/acik-uclu/analiz")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await baskanB.PostAsJsonAsync($"/api/bolumler/{bolumB}/raporlar/{listeA[0].Id}/revizyon", new { aciklama = "x" })).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Oku<List<GonderilenRaporDto>>(await dekan.GetAsync("/api/yonetim/raporlar"))).Should().ContainSingle();
        (await dekan.GetAsync($"/api/dersler/{ders}/sinavlar/Vize/acik-uclu/analiz")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Revizyon: açıklama zorunlu; hoca notu görür, rapor başkanın listesinden düşer.
        (await baskanA.PostAsJsonAsync($"/api/bolumler/{bolumA}/raporlar/{listeA[0].Id}/revizyon", new { aciklama = " " })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await baskanA.PostAsJsonAsync($"/api/bolumler/{bolumA}/raporlar/{listeA[0].Id}/revizyon", new { aciklama = "Çıktı açıklaması eksik" })).EnsureSuccessStatusCode();
        (await Oku<List<GonderilenRaporDto>>(await baskanA.GetAsync($"/api/bolumler/{bolumA}/raporlar"))).Should().BeEmpty();
        var vize = (await Oku<List<RaporDurumuDto>>(await hoca.GetAsync(raporlar)))[0];
        vize.Durum.Should().Be(RaporDurumu.RevizyonIstendi);
        vize.RevizyonAciklamasi.Should().Be("Çıktı açıklaması eksik");
        (await baskanA.GetAsync($"/api/dersler/{ders}/sinavlar/Vize/acik-uclu/analiz")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Yeniden gönder; sonra sınavda değişiklik → taslak.
        await Oku<RaporDurumuDto>(await hoca.PostAsJsonAsync($"{raporlar}/gonder", new { tur = "SinavAnalizi", sinavTuru = "Vize" }));
        await SinavGirAsync(hoca, ders, "Final");
        await Oku<RaporDurumuDto>(await hoca.PostAsJsonAsync($"{raporlar}/gonder", new { tur = "DonemDegerlendirmesi" }));
        (await baskanA.GetAsync($"/api/dersler/{ders}/donem-degerlendirme")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await baskanA.PostAsync($"/api/dersler/{ders}/donem-degerlendirme/yeniden-hesapla", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await hoca.PostAsync($"/api/dersler/{ders}/sinavlar/Final/duzenlemeye-ac", null)).EnsureSuccessStatusCode();

        var son = await Oku<List<RaporDurumuDto>>(await hoca.GetAsync(raporlar));
        son.Single(d => d.SinavTuru == SinavTuru.Vize).Durum.Should().Be(RaporDurumu.Gonderildi, "Final'deki değişiklik Vize analizini etkilemez");
        var donem = son.Single(d => d.Tur == RaporTuru.DonemDegerlendirmesi);
        donem.Durum.Should().Be(RaporDurumu.Taslak, "her sınav dönem notunu etkiler");
        donem.Gecmis.Select(g => g.Durum).Should().Equal(RaporDurumu.Taslak, RaporDurumu.Gonderildi);
        son.Single(d => d.SinavTuru == SinavTuru.Vize).Gecmis.Should().HaveCount(3);

        // İşlem kaydı
        var kayitlar = await Oku<IslemKayitlariDto>(await dekan.GetAsync("/api/islem-kayitlari?kapsam=Fakulte"));
        kayitlar.Kayitlar.Count(k => k.Tur == IslemTuru.RaporGonderme).Should().Be(3);
        kayitlar.Kayitlar.Should().ContainSingle(k => k.Tur == IslemTuru.RaporRevizyon && k.Rol == "Bölüm Başkanı");
    }
}
