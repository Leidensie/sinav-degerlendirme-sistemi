using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sds.Application.Dersler;
using Sds.Application.Eslestirme;
using Sds.Application.Sinavlar;
using Sds.Domain.Dersler;
using Sds.Domain.Eslestirme;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.Domain.Sinavlar;
using Sds.Infrastructure.Veritabani;
using Sds.IntegrationTests.Altyapi;
using Sds.OrnekVeri;

namespace Sds.IntegrationTests;

/// <summary>Çoktan seçmeli sihirbazın 1–3. adımları, örnek veri üreticisinin dosyalarıyla (GEREKSINIMLER §7.1–7.3, §15).</summary>
public class SinavSihirbaziTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private static readonly OrnekVeriSeti Veri = OrnekVeriUretici.Uret();
    private static readonly IReadOnlyDictionary<string, byte[]> Dosyalar = OrnekVeriYazici.Dosyalar(Veri);

    private string _token = string.Empty;
    private string _sinav = string.Empty;

    private async Task<Guid> HazirlaAsync(string tur = "Vize")
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        _token = (await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1")).Token;
        var ders = new { Id = await DersAcAsync(await KullaniciIdAsync("hoca@selcuk.edu.tr")) };
        var yanit = await Istemci(_token).PostAsJsonAsync($"/api/dersler/{ders.Id}/sinavlar", new { tur, format = "CoktanSecmeli" });
        yanit.StatusCode.Should().Be(HttpStatusCode.Created);
        _sinav = $"/api/dersler/{ders.Id}/sinavlar/{tur}";
        return ders.Id;
    }

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        if (!yanit.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{(int)yanit.StatusCode}: {await yanit.Content.ReadAsStringAsync()}");
        }

        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    private Task<HttpResponseMessage> YukleIstegiAsync(string tur, string dosyaAdi, byte[]? icerik = null, string? token = null)
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(icerik ?? Dosyalar[dosyaAdi]);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(dosya, "dosya", dosyaAdi);
        return Istemci(token ?? _token).PostAsync($"{_sinav}/dosyalar/{tur}", form);
    }

    private async Task<DosyalarDto> YukleAsync(string tur, string dosyaAdi) => await OkuAsync<DosyalarDto>(await YukleIstegiAsync(tur, dosyaAdi));

    private Task<T> PostAsync<T>(string yol, object? govde = null) =>
        Istemci(_token).PostAsJsonAsync($"{_sinav}/{yol}", govde ?? new { }).ContinueWith(t => OkuAsync<T>(t.Result)).Unwrap();

    /// <summary>A anahtarı optiğin cevap anahtarı satırından, B metinden.</summary>
    private object AnahtarIstegi(int kitapcikSayisi = 2) => new
    {
        maksPuan = 100,
        soruSayisi = Veri.SoruSayisi,
        kitapcikSayisi,
        dinamikPuan = true,
        cokluDogru = false,
        kitapciklar = new[]
        {
            new { kitapcik = "A", kaynakSatirNo = (int?)Veri.AnahtarSatirNo(), cevaplar = Veri.AnahtarA.Select(c => c.ToString()).ToArray(), puanlar = Array.Empty<decimal>() },
            new { kitapcik = "B", kaynakSatirNo = (int?)null, cevaplar = Veri.AnahtarB.Select(c => c.ToString()).ToArray(), puanlar = Array.Empty<decimal>() },
        }.Take(kitapcikSayisi),
    };

    private async Task<EslestirmeDto> AnahtariTamamlaAsync()
    {
        await OkuAsync<CevapAnahtariDto>(await Istemci(_token).PutAsJsonAsync($"{_sinav}/cevap-anahtari", AnahtarIstegi()));
        await PostAsync<CevapAnahtariDto>("cevap-anahtari/tamamla");
        return await OkuAsync<EslestirmeDto>(await Istemci(_token).GetAsync($"{_sinav}/eslestirme"));
    }

    [Fact]
    public async Task Ornek_veriyle_uc_adim_tamamlanir()
    {
        var dersId = await HazirlaAsync();

        // Adım 1
        var dosyalar = await YukleAsync("optik", "optik.txt");
        dosyalar.Optik!.KayitSayisi.Should().Be(110);
        dosyalar.Optik.AnahtarSatiriSayisi.Should().Be(2);
        dosyalar.Optik.BosNumaraSayisi.Should().Be(2);
        dosyalar.Optik.SoruSayisi.Should().Be(25, "satır sonundaki boşluklar soru sayılmaz");
        dosyalar.Optik.Kodlama.Should().Be("UTF-8");
        dosyalar.Optik.Uyarilar.Should().Contain(u => u.Satir == Veri.SatirNo(Veri.OkunamayanHaneli) && u.Mesaj.Contains("okunamayan hane"));
        dosyalar.Optik.Uyarilar.Should().Contain(u => u.Mesaj == "2 adet numarası boş kayıt tespit edildi ve otomatik olarak tanımlandı.");
        dosyalar.Tamam.Should().BeFalse();
        await YukleAsync("sinif-listesi", "sinif-listesi-sube-1.xlsx");
        dosyalar = await YukleAsync("sinif-listesi", "sinif-listesi-sube-2.xlsx");
        dosyalar.SinifListeleri.Select(l => l.Sira).Should().Equal(1, 2);
        dosyalar.OgrenciSayisi.Should().Be(110);
        dosyalar.Tamam.Should().BeTrue();
        dosyalar.Sinav.TamamlananAdim.Should().Be(1);

        // Adım 2: başlangıç değerleri optikten önerilir
        var anahtar = await OkuAsync<CevapAnahtariDto>(await Istemci(_token).GetAsync($"{_sinav}/cevap-anahtari"));
        anahtar.Kaydedildi.Should().BeFalse();
        anahtar.SoruSayisi.Should().Be(25);
        anahtar.KitapcikSayisi.Should().Be(2);
        anahtar.Kitapciklar[0].Puanlar.Should().AllSatisfy(p => p.Should().Be(4));
        // Anahtar satırları (000000000) kitapçıklarına göre ön seçili gelir.
        anahtar.Kitapciklar.Select(k => k.KaynakSatirNo).Should().Equal(Veri.AnahtarSatirNo('A'), Veri.AnahtarSatirNo('B'));
        string.Concat(anahtar.Kitapciklar[0].Cevaplar).Should().Be(Veri.AnahtarA);
        string.Concat(anahtar.Kitapciklar[1].Cevaplar).Should().Be(Veri.AnahtarB);
        var satirlar = await OkuAsync<List<OptikSatiriDto>>(await Istemci(_token).GetAsync($"{_sinav}/optik-satirlari"));
        satirlar.Should().HaveCount(110);
        satirlar[Veri.AnahtarSatirNo() - 1].Cevaplar.Should().Be(Veri.AnahtarA);
        satirlar.Where(s => s.AnahtarSatiri).Select(s => s.SatirNo).Should().Equal(1, 2);

        var eslestirme = await AnahtariTamamlaAsync();

        // Adım 3: OZET.md'deki beklenen sonuç
        // B anahtarı elle girildi ama 2. satır (000000000) yine de öğrenci sayılmaz.
        eslestirme.Sayilar.OptikToplam.Should().Be(108);
        eslestirme.Sayilar.Eslesen.Should().Be(104);
        eslestirme.Sayilar.Oneri.Should().Be(4);
        eslestirme.Sayilar.OptikEslesmemis.Should().Be(4);
        eslestirme.Sayilar.ListeEslesmemis.Should().Be(6);
        var numaraOnerisi = eslestirme.Oneriler.Single(o => o.Tur == OneriTuru.BenzerNumara);
        eslestirme.Optik.Single(o => o.Id == numaraOnerisi.OptikId).OgrenciNo.Should().Be(Veri.HataliNumara);
        eslestirme.Liste.Single(l => l.Id == numaraOnerisi.ListeId).OgrenciNo.Should().Be(Veri.HataliNumarali.No);
        numaraOnerisi.FarkliHane.Should().Be(0);
        var okunamayan = eslestirme.Oneriler.Single(o => o.Tur == OneriTuru.OkunamayanHane);
        eslestirme.Optik.Single(o => o.Id == okunamayan.OptikId).OgrenciNo.Should().Be(Veri.OkunamayanHaneliNumara);
        eslestirme.Liste.Single(l => l.Id == okunamayan.ListeId).OgrenciNo.Should().Be(Veri.OkunamayanHaneli.No);
        okunamayan.FarkliHane.Should().Be(OrnekVeriUretici.OkunamayanHane);

        // Numarası boş iki kayıt adlarıyla önerilir (OZET.md: BOS-01 → 233301044, BOS-02 → 233301035).
        var adOnerileri = eslestirme.Oneriler.Where(o => o.Tur == OneriTuru.BenzerAd)
            .Select(o => (eslestirme.Optik.Single(k => k.Id == o.OptikId).SatirNo, eslestirme.Liste.Single(l => l.Id == o.ListeId).OgrenciNo, o.FarkliHane))
            .ToList();
        adOnerileri.Should().BeEquivalentTo(Veri.NumarasiBosOlanlar.Select(b => (Veri.SatirNo(b), b.No, (int?)null)));

        eslestirme = await PostAsync<EslestirmeDto>("eslestirme/eslestir", new
        {
            kaynak = "Oneri",
            ciftler = eslestirme.Oneriler.Select(o => new { optikId = o.OptikId, listeId = o.ListeId }).ToArray(),
        });
        eslestirme.Oneriler.Should().BeEmpty();
        eslestirme.Sayilar.OptikEslesmemis.Should().Be(0);
        eslestirme.Sayilar.ListeEslesmemis.Should().Be(2);
        eslestirme.TamamlanmaHatalari.Should().BeEmpty();

        // Sayfa yenilense de taslak durur
        eslestirme = await OkuAsync<EslestirmeDto>(await Istemci(_token).GetAsync($"{_sinav}/eslestirme"));
        eslestirme.Sayilar.Eslesen.Should().Be(108);

        eslestirme = await PostAsync<EslestirmeDto>("eslestirme/tamamla");
        eslestirme.Tamamlandi.Should().BeTrue();
        eslestirme.Sinav.TamamlananAdim.Should().Be(3);

        await using (var scope = Fabrika.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
            var ogrenciler = await db.Set<SinavOgrencisi>().Where(o => o.SinavId == eslestirme.Sinav.Id).ToListAsync();
            ogrenciler.Should().HaveCount(110);
            ogrenciler.Where(o => o.Durum == OgrenciDurumu.Girmedi).Select(o => o.OgrenciNo)
                .Should().BeEquivalentTo(Veri.Girmeyenler.Select(g => g.No));
            ogrenciler.Where(o => o.Durum == OgrenciDurumu.Girmedi).Should().OnlyContain(o => o.HamPuan == SinavOgrencisi.GirmediPuani);
            var bos = ogrenciler.Single(o => o.OgrenciNo == Veri.NumarasiBosOlanlar[0].No);
            bos.Durum.Should().Be(OgrenciDurumu.Girdi);
            bos.EslesmeKaynagi.Should().Be(EslesmeKaynagi.Oneri);
            bos.Kitapcik.Should().BeOneOf("A", "B");
        }

        var detay = await OkuAsync<DersDetayDto>(await Istemci(_token).GetAsync($"/api/dersler/{dersId}"));
        var vize = detay.Sinavlar.Single(s => s.Tur == SinavTuru.Vize);
        vize.SinavVar.Should().BeTrue();
        vize.Durum.Should().Be(SinavDurumu.Taslak);
        vize.TamamlananAdim.Should().Be(3);
        detay.DonemDegerlendirmeAcik.Should().BeFalse();
        detay.Silinebilir.Should().BeFalse();
    }

    [Fact]
    public async Task Hatali_optik_satirinin_ogrencisi_eslestirmede_isaretlenir()
    {
        await HazirlaAsync();
        var dosyalar = await YukleAsync("optik", "optik-hatali-satir.txt");
        await YukleAsync("sinif-listesi", "sinif-listesi.xlsx");
        var kesik = Veri.OptikSatirlari[OrnekVeriYazici.KesikSatirIndeksi(Veri)].Ogrenci!;

        dosyalar.Optik!.Hatalar.Should().ContainSingle().Which.Satir.Should().Be(OrnekVeriYazici.KesikSatirIndeksi(Veri) + 1);
        var eslestirme = await AnahtariTamamlaAsync();

        eslestirme.HataliSatirlar.Should().ContainSingle().Which.OgrenciNo.Should().Be(kesik.No);
        var ogrenci = eslestirme.Liste.Single(l => l.OgrenciNo == kesik.No);
        ogrenci.EslesenOptikId.Should().BeNull();
        ogrenci.HataliOptikSatirNo.Should().Be(OrnekVeriYazici.KesikSatirIndeksi(Veri) + 1);
        eslestirme.Liste.Where(l => l.HataliOptikSatirNo is not null).Should().ContainSingle();
    }

    [Fact]
    public async Task Sinav_turu_uyusmayan_optik_uyari_verir_ama_kabul_edilir()
    {
        await HazirlaAsync("Final");

        var dosyalar = await YukleAsync("optik", "optik.txt");

        dosyalar.Optik!.Kodlama.Should().Be("UTF-8");
        dosyalar.Optik.Uyarilar.Should().Contain(u =>
            u.Mesaj == "108 kayıtta sınav türü 'Vize' (1) işaretli, ancak bu sınav 'Final'. Doğru dosyayı yüklediğinizden emin olun.");
    }

    [Fact]
    public async Task Okunamayan_dosya_400_doner_ucuncu_liste_reddedilir_optik_yeniden_yuklenebilir()
    {
        await HazirlaAsync();

        var bozuk = await YukleIstegiAsync("sinif-listesi", "liste.xlsx", "bozuk"u8.ToArray());
        bozuk.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await bozuk.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().StartWith("Sınıf listesinde okunabilir öğrenci yok.");
        (await YukleIstegiAsync("optik", "optik.txt", [])).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await YukleAsync("sinif-listesi", "sinif-listesi-sube-1.xlsx");
        await YukleAsync("sinif-listesi", "sinif-listesi-sube-2.xlsx");
        var ucuncu = await YukleIstegiAsync("sinif-listesi", "sinif-listesi.xlsx");
        ucuncu.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ucuncu.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().StartWith("En fazla 2 sınıf listesi");

        var silindi = await OkuAsync<DosyalarDto>(await Istemci(_token).DeleteAsync($"{_sinav}/dosyalar/sinif-listesi/1"));
        silindi.SinifListeleri.Select(l => l.Sira).Should().Equal(2);
        (await YukleAsync("sinif-listesi", "sinif-listesi-sube-1.xlsx")).SinifListeleri.Select(l => l.Sira).Should().Equal(1, 2);

        await YukleAsync("optik", "optik.txt");
        (await YukleAsync("optik", "optik-1254.txt")).Optik!.Kodlama.Should().Be("Windows-1254");

        var sifir = await PostAsync<DosyalarDto>("dosyalar/sifirla");
        sifir.Optik.Should().BeNull();
        sifir.SinifListeleri.Should().BeEmpty();
        await using var scope = Fabrika.Services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<SdsDbContext>().Set<SinavDosyaIcerigi>().CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Eksik_anahtarla_ileri_gecilmez_dosyalar_yokken_anahtar_kaydedilmez()
    {
        await HazirlaAsync();

        var dosyasiz = await Istemci(_token).PutAsJsonAsync($"{_sinav}/cevap-anahtari", AnahtarIstegi());
        dosyasiz.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await YukleAsync("optik", "optik.txt");
        await YukleAsync("sinif-listesi", "sinif-listesi.xlsx");
        var kayit = await OkuAsync<CevapAnahtariDto>(await Istemci(_token).PutAsJsonAsync($"{_sinav}/cevap-anahtari", new
        {
            maksPuan = 100,
            soruSayisi = 25,
            kitapcikSayisi = 1,
            dinamikPuan = true,
            cokluDogru = false,
            kitapciklar = new[] { new { kitapcik = "A", kaynakSatirNo = (int?)null, cevaplar = Enumerable.Repeat("", 25).ToArray(), puanlar = Array.Empty<decimal>() } },
        }));
        kayit.Kaydedildi.Should().BeTrue();
        kayit.TamamlanmaHatalari.Should().ContainSingle().Which.Should().StartWith("A kitapçığında cevabı girilmemiş sorular var");

        var ileri = await Istemci(_token).PostAsJsonAsync($"{_sinav}/cevap-anahtari/tamamla", new { });
        ileri.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Istemci(_token).GetAsync($"{_sinav}/eslestirme")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Istemci(_token).PostAsJsonAsync($"{_sinav}/eslestirme/tamamla", new { })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Ayni_turde_ikinci_sinav_acilamaz_taslak_silinince_ders_silinebilir()
    {
        var dersId = await HazirlaAsync();
        await KullaniciEkleAsync("baskan@selcuk.edu.tr", "BaskanSifre1", Rol.BolumBaskani);
        var baskan = Istemci((await GirisAsync("baskan@selcuk.edu.tr", "BaskanSifre1")).Token);
        var dersAdresi = $"/api/bolumler/{VarsayilanKurum.BolumId}/dersler/{dersId}";

        var ikinci = await Istemci(_token).PostAsJsonAsync($"/api/dersler/{dersId}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" });
        ikinci.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ikinci.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().StartWith("Bu derste Vize sınavı zaten var.");
        var final = $"/api/dersler/{dersId}/sinavlar/Final";
        (await Istemci(_token).PostAsJsonAsync($"/api/dersler/{dersId}/sinavlar", new { tur = "Final", format = "AcikUclu" }))
            .StatusCode.Should().Be(HttpStatusCode.Created, "açık uçlu sınav Aşama 7'de açıldı");

        (await baskan.DeleteAsync(dersAdresi)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await YukleAsync("optik", "optik.txt");
        (await Istemci(_token).DeleteAsync(_sinav)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Istemci(_token).DeleteAsync(final)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Istemci(_token).GetAsync(_sinav)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await baskan.DeleteAsync(dersAdresi)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Baska_ogretim_uyesi_sinav_uclarina_erisemez()
    {
        var dersId = await HazirlaAsync();
        await KullaniciEkleAsync("baska@selcuk.edu.tr", "BaskaSifre1", Rol.OgretimElemani | Rol.Dekanlik);
        var baska = (await GirisAsync("baska@selcuk.edu.tr", "BaskaSifre1")).Token;

        (await Istemci(baska).GetAsync(_sinav)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).GetAsync($"{_sinav}/dosyalar")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await YukleIstegiAsync("optik", "optik.txt", token: baska)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).GetAsync($"{_sinav}/eslestirme")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).DeleteAsync(_sinav)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).PostAsJsonAsync($"/api/dersler/{dersId}/sinavlar", new { tur = "Final", format = "CoktanSecmeli" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci().GetAsync(_sinav)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Varsayilan_optik_format_ayari_baslangicta_veritabanina_yazilir()
    {
        await HazirlaAsync();
        await using (var scope = Fabrika.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<Sds.Application.Ayarlar.SistemAyarlari>().VarsayilanlariEkleAsync();
        }

        var dosyalar = await OkuAsync<DosyalarDto>(await Istemci(_token).GetAsync($"{_sinav}/dosyalar"));

        dosyalar.GuncelOptikFormat.Should().Be(Sds.Domain.Optik.OptikFormatAyari.Varsayilan);
        await using var s2 = Fabrika.Services.CreateAsyncScope();
        (await s2.ServiceProvider.GetRequiredService<SdsDbContext>().SistemAyarlari.CountAsync()).Should().Be(5); // optik format, sınav türü kodları, analiz eşikleri, notlandırma yönetmeliği, harf notu şemaları
    }

    [Fact]
    public async Task Veritabaninda_eski_varsayilan_optik_ayari_varsa_yenisiyle_degistirilir_degistirilmis_ayar_korunur()
    {
        await HazirlaAsync();
        var json = Sds.Application.Ayarlar.SistemAyarlari.Json;
        var degistirilmis = Sds.Domain.Optik.OptikFormatAyari.Varsayilan with { CevapBitis = 66 };

        async Task<Sds.Domain.Optik.OptikFormatAyari> YazVeBaslatAsync(Sds.Domain.Optik.OptikFormatAyari kayitli)
        {
            await using (var scope = Fabrika.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
                var kayit = await db.SistemAyarlari.SingleAsync(a => a.Anahtar == Sds.Domain.Ayarlar.SistemAyari.OptikFormat);
                kayit.Guncelle(System.Text.Json.JsonSerializer.Serialize(kayitli, json), DateTimeOffset.UtcNow);
                await db.SaveChangesAsync();
            }

            await using (var scope = Fabrika.Services.CreateAsyncScope())
            {
                await scope.ServiceProvider.GetRequiredService<Sds.Application.Ayarlar.SistemAyarlari>().VarsayilanlariEkleAsync();
            }

            return (await OkuAsync<DosyalarDto>(await Istemci(_token).GetAsync($"{_sinav}/dosyalar"))).GuncelOptikFormat;
        }

        await using (var scope = Fabrika.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<Sds.Application.Ayarlar.SistemAyarlari>().VarsayilanlariEkleAsync();
        }

        (await YazVeBaslatAsync(Sds.Domain.Optik.OptikFormatAyari.EskiVarsayilan)).Should().Be(Sds.Domain.Optik.OptikFormatAyari.Varsayilan);
        (await YazVeBaslatAsync(degistirilmis)).Should().Be(degistirilmis);
    }
}
