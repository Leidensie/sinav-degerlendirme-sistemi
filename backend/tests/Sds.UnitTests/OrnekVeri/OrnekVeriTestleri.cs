using FluentAssertions;
using Sds.Application.PuanListesi;
using Sds.Domain.Ogrenciler;
using Sds.Domain.Optik;
using Sds.Infrastructure.Dosyalar;
using Sds.OrnekVeri;

namespace Sds.UnitTests.OrnekVeri;

/// <summary>Üreticinin dosyaları gerçek okuyucularla okunur; GEREKSINIMLER §15'teki özel durumlar korunmalı.</summary>
public class OrnekVeriTestleri
{
    private static readonly OrnekVeriSeti Veri = OrnekVeriUretici.Uret();
    private static readonly IReadOnlyDictionary<string, byte[]> Dosyalar = OrnekVeriYazici.Dosyalar(Veri);

    private static MemoryStream Ac(string ad) => new(Dosyalar[ad]);

    [Fact]
    public void Ayni_tohum_ayni_dosyalari_uretir()
    {
        var tekrar = OrnekVeriYazici.Dosyalar(OrnekVeriUretici.Uret());

        tekrar["optik.txt"].Should().Equal(Dosyalar["optik.txt"]);
        tekrar["OZET.md"].Should().Equal(Dosyalar["OZET.md"]);
        OrnekVeriUretici.Uret(7).AnahtarA.Should().NotBe(Veri.AnahtarA);
    }

    [Fact]
    public void Veri_seti_gereksinimdeki_ozel_durumlari_icerir()
    {
        Veri.Ogrenciler.Should().HaveCount(110);
        Veri.Ogrenciler.Select(o => o.No).Should().OnlyHaveUniqueItems();
        Veri.SoruSayisi.Should().Be(25);
        Veri.OptikSatirlari.Should().HaveCount(110 - 2 + 1);
        Veri.Girmeyenler.Should().HaveCount(2);
        Veri.NumarasiBosOlanlar.Should().HaveCount(2);
        Veri.OptikSatirlari.Select(s => s.Kitapcik).Distinct().Should().BeEquivalentTo(['A', 'B']);
        Veri.HataliNumara.Should().HaveLength(9).And.NotBe(Veri.HataliNumarali.No);
        Veri.HataliNumara[1..].Should().Be(Veri.HataliNumarali.No[1..]);
        Veri.BdenAya.Should().BeEquivalentTo(Enumerable.Range(0, 25));
    }

    [Theory]
    [InlineData("optik.txt", "Windows-1254")]
    [InlineData("optik-utf8.txt", "UTF-8")]
    public async Task Optik_dosyasi_hatasiz_okunur_ozel_durumlar_korunur(string dosya, string kodlama)
    {
        var sonuc = await new OptikParser().AyristirAsync(Ac(dosya), OptikFormatAyari.Varsayilan);

        sonuc.Kodlama.Should().Be(kodlama);
        sonuc.Hatalar.Should().BeEmpty();
        sonuc.SoruSayisi.Should().Be(25);
        sonuc.Kayitlar.Should().HaveCount(109);
        sonuc.BosNumaraSayisi.Should().Be(2);

        var anahtar = sonuc.Kayitlar[Veri.AnahtarSatirNo - 1];
        anahtar.Cevaplar.Should().Be(Veri.AnahtarA);
        anahtar.Kitapcik.Should().Be("A");

        var sinif = Veri.Ogrenciler.Select(o => o.No).ToHashSet();
        var ogrenciKayitlari = sonuc.Kayitlar.Where(k => k.SatirNo != Veri.AnahtarSatirNo).ToList();
        ogrenciKayitlari.Count(k => sinif.Contains(k.OgrenciNo)).Should().Be(105);
        ogrenciKayitlari.Where(k => !sinif.Contains(k.OgrenciNo) && !OgrenciNoKurali.GeciciMi(k.OgrenciNo))
            .Select(k => k.OgrenciNo).Should().Equal(Veri.HataliNumara);
        Veri.Girmeyenler.Should().OnlyContain(o => sonuc.Kayitlar.All(k => k.OgrenciNo != o.No));

        // Türkçe adlar her iki kodlamada da doğru okunur (alan 21 karakterle sınırlı).
        foreach (var kayit in ogrenciKayitlari)
        {
            var beklenen = Veri.OptikSatirlari[kayit.SatirNo - 1].AdSoyad;
            kayit.AdSoyad.Should().Be(beklenen.Length > 21 ? beklenen[..21].TrimEnd() : beklenen);
        }

        foreach (var o in Veri.KucukHarfliCevaplilar)
        {
            sonuc.Kayitlar[Veri.SatirNo(o) - 1].Cevaplar.Should().MatchRegex("^[A-E-]{25}$");
        }
    }

    [Fact]
    public async Task Sinif_listeleri_hatasiz_okunur_subeler_toplami_tum_listedir()
    {
        var okuyucu = new SinifListesiOkuyucu();

        var tum = await okuyucu.OkuAsync(Ac("sinif-listesi.xlsx"));
        var sube1 = await okuyucu.OkuAsync(Ac("sinif-listesi-sube-1.xlsx"));
        var sube2 = await okuyucu.OkuAsync(Ac("sinif-listesi-sube-2.xlsx"));

        foreach (var s in new[] { tum, sube1, sube2 })
        {
            s.Hatalar.Should().BeEmpty();
            s.Uyarilar.Should().BeEmpty();
        }

        tum.Ogrenciler.Select(o => (o.OgrenciNo, o.AdSoyad))
            .Should().Equal(Veri.Ogrenciler.Select(o => (o.No, o.AdSoyad)));
        sube1.Ogrenciler.Concat(sube2.Ogrenciler).Select(o => o.OgrenciNo)
            .Should().BeEquivalentTo(Veri.Ogrenciler.Select(o => o.No));
        tum.Ogrenciler.Should().Contain(o => o.OgrenciNo.StartsWith('0'));
        sube2.Ogrenciler.Should().Contain(o => o.OgrenciNo.StartsWith('0'), "sayı olarak yazılan numaralarda da baştaki sıfır korunmalı");
    }

    [Fact]
    public async Task Eski_bicim_xls_sinif_listesi_xlsx_ile_ayni_sonucu_verir()
    {
        Dosyalar["sinif-listesi-eski.xls"][..8].Should().Equal(0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1);

        var xls = await new SinifListesiOkuyucu().OkuAsync(Ac("sinif-listesi-eski.xls"));

        xls.Hatalar.Should().BeEmpty();
        xls.Uyarilar.Should().BeEmpty();
        xls.BaslikSatiri.Should().Be(5);
        xls.Ogrenciler.Select(o => (o.SatirNo, o.OgrenciNo, o.AdSoyad))
            .Should().Equal(Veri.Ogrenciler.Select((o, i) => (6 + i, o.No, o.AdSoyad)));
        xls.Ogrenciler.Should().Contain(o => o.OgrenciNo.StartsWith('0'));
    }

    [Fact]
    public async Task Acik_uclu_puan_listesi_soru_bazli_okunur()
    {
        var sonuc = await new PuanListesiOkuyucu().OkuAsync(Ac("acik-uclu-puanlar.xlsx"), PuanListesiSecenekleri.SinavPuani);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.SoruSayisi.Should().Be(10);
        sonuc.Satirlar.Should().HaveCount(110);
        sonuc.Satirlar.Count(s => s.Puan is null).Should().Be(2);
        sonuc.Uyarilar.Should().ContainSingle().Which.Mesaj.Should().Contain("uyuşmuyor");

        foreach (var satir in sonuc.Satirlar.Where(s => s.Puan is not null))
        {
            satir.Puan.Should().Be(Veri.AcikUcluPuanlar[satir.OgrenciNo]!.Sum());
            satir.Puan.Should().BeInRange(0, 100);
        }
    }

    [Fact]
    public async Task Yalniz_puanli_liste_ek_not_ve_gano_listeleri_okunur()
    {
        var okuyucu = new PuanListesiOkuyucu();

        var puan = await okuyucu.OkuAsync(Ac("acik-uclu-yalniz-puan.xlsx"), PuanListesiSecenekleri.SinavPuani);
        var proje = await okuyucu.OkuAsync(Ac("proje-notlari.xlsx"), PuanListesiSecenekleri.EkNot);
        var gano = await okuyucu.OkuAsync(Ac("gano.xlsx"), PuanListesiSecenekleri.Gano);

        puan.Hatalar.Should().BeEmpty();
        puan.Satirlar.Count(s => s.Puan is null).Should().Be(2);

        proje.Hatalar.Should().BeEmpty();
        proje.Satirlar.Should().HaveCount(109);
        var sinif = Veri.Ogrenciler.Select(o => o.No).ToHashSet();
        proje.Satirlar.Where(s => !sinif.Contains(s.OgrenciNo)).Should().ContainSingle();

        gano.Hatalar.Should().BeEmpty();
        gano.Satirlar.Should().HaveCount(110).And.OnlyContain(s => s.Puan >= 0 && s.Puan <= 4);
        gano.Satirlar[0].Puan.Should().Be(Veri.Ganolar[gano.Satirlar[0].OgrenciNo]);
    }

    [Fact]
    public void Optik_satiri_verilen_ayardaki_konumlara_yazilir()
    {
        var ayar = OptikFormatAyari.Varsayilan with { SinavTuru = null, AdSoyad = new AlanAraligi(9, 30) };
        var satir = new OptikSatiri("233301014", "ÇİĞDEM ŞAHİN", 'B', "AB C*", null);

        var metin = OrnekVeriYazici.OptikSatiriYaz(satir, ayar);

        metin.Should().Be("233301014ÇİĞDEM ŞAHİN          BAB C*");
    }

    [Fact]
    public async Task Hatali_satirli_optikte_tek_satir_okunamaz_ve_numarasi_bilinir()
    {
        var kesik = Veri.OptikSatirlari[OrnekVeriYazici.KesikSatirIndeksi(Veri)];

        var sonuc = await new OptikParser().AyristirAsync(Ac("optik-hatali-satir.txt"), OptikFormatAyari.Varsayilan);

        sonuc.Kayitlar.Should().HaveCount(Veri.OptikSatirlari.Count - 1);
        var hatali = sonuc.HataliSatirlar.Should().ContainSingle().Subject;
        hatali.SatirNo.Should().Be(OrnekVeriYazici.KesikSatirIndeksi(Veri) + 1);
        hatali.OgrenciNo.Should().Be(kesik.Ogrenci!.No);
    }
}
