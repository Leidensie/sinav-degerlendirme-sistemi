using FluentAssertions;
using Sds.Application.PuanListesi;
using Sds.Infrastructure.Dosyalar;
using Sds.UnitTests.Sahte;

namespace Sds.UnitTests.PuanListesi;

public class PuanListesiOkuyucuTestleri
{
    private readonly PuanListesiOkuyucu _okuyucu = new();

    /// <summary>Üst sınırı olan genel bir değer listesi (okuyucunun aralık ve tekrar denetimleri için).</summary>
    private static readonly PuanListesiSecenekleri DortlukListe = new(
        DegerBasliklari: ["GANO"], DegerBasligiIcerir: ["GANO"], SoruSutunlariniOku: false, EnAz: 0, EnFazla: 4);

    private Task<PuanListesiOkumaSonucu> Oku(PuanListesiSecenekleri secenekler, params object?[][] satirlar) =>
        _okuyucu.OkuAsync(ExcelYardimcisi.Olustur(satirlar), secenekler);

    [Fact]
    public async Task Soru_bazli_sutunlar_okunur_puan_soru_toplamidir()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Ders: BIL101"],
            ["Öğrenci No", "Adı Soyadı", "S1", "S2", "S3", "Toplam"],
            ["233301014", "Ahmet Yılmaz", 10, 7.5, 0, 17.5],
            ["233301015", "Ayşe Demir", 5, null, 3, 8]);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Uyarilar.Should().BeEmpty();
        sonuc.BaslikSatiri.Should().Be(2);
        sonuc.SoruSayisi.Should().Be(3);
        sonuc.DegerSutunu.Should().Be(6);
        sonuc.Satirlar[0].Should().BeEquivalentTo(new
        {
            SatirNo = 3,
            OgrenciNo = "233301014",
            AdSoyad = "Ahmet Yılmaz",
            Puan = 17.5m,
            SoruPuanlari = new decimal?[] { 10m, 7.5m, 0m },
        });
        sonuc.Satirlar[1].SoruPuanlari.Should().Equal(5m, null, 3m);
        sonuc.Satirlar[1].Puan.Should().Be(8m);
    }

    [Fact]
    public async Task Dosyadaki_toplam_soru_toplamiyla_uyusmazsa_uyarilir_soru_toplami_esas_alinir()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["No", "Ad Soyad", "S1", "S2", "Toplam"],
            ["233301014", "Ahmet Yılmaz", 10, 7, 20]);

        sonuc.Satirlar[0].Puan.Should().Be(17m);
        var uyari = sonuc.Uyarilar.Should().ContainSingle().Subject;
        uyari.Satir.Should().Be(2);
        uyari.Mesaj.Should().Contain("20").And.Contain("17");
    }

    [Fact]
    public async Task Toplam_sutunu_yoksa_puan_soru_toplamidir()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Öğrenci No", "Adı Soyadı", "Soru 1", "Soru 2"],
            ["233301014", "Ahmet Yılmaz", 4, 6]);

        sonuc.DegerSutunu.Should().BeNull();
        sonuc.SutunSecimiGerekli.Should().BeFalse();
        sonuc.SoruSayisi.Should().Be(2);
        sonuc.Satirlar[0].Puan.Should().Be(10m);
    }

    [Fact]
    public async Task Rakam_basliklari_da_soru_sutunudur()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Öğrenci No", "Adı Soyadı", "1", "2", "3"],
            ["233301014", "Ahmet Yılmaz", 1, 2, 3]);

        sonuc.SoruSayisi.Should().Be(3);
        sonuc.Satirlar[0].Puan.Should().Be(6m);
    }

    [Fact]
    public async Task Kesintili_soru_numaralari_hata_verir_soru_sutunlari_kullanilmaz()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Öğrenci No", "Adı Soyadı", "S1", "S2", "S4", "Puan"],
            ["233301014", "Ahmet Yılmaz", 1, 2, 3, 6]);

        sonuc.SoruSayisi.Should().Be(0);
        sonuc.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain("S4");
        sonuc.Satirlar[0].Puan.Should().Be(6m);
        sonuc.Satirlar[0].SoruPuanlari.Should().BeEmpty();
    }

    [Fact]
    public async Task Yalniz_puan_sutunu_olan_obis_listesi_okunur()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Sıra", "Öğrenci No", "Adı", "Soyadı", "PUAN"],
            [1, "233301014", "Ahmet", "Yılmaz", 85],
            [2, "233301015", "Ayşe", "Demir", "72,5"],
            [3, "233301016", "Mehmet", "Öz", "64.5"]);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.SoruSayisi.Should().Be(0);
        sonuc.Satirlar.Select(s => s.Puan).Should().Equal(85m, 72.5m, 64.5m);
        sonuc.Satirlar[0].AdSoyad.Should().Be("Ahmet Yılmaz");
        sonuc.Satirlar[0].SoruPuanlari.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("G")]
    [InlineData("girmedi")]
    [InlineData("GİRMEDİ")]
    [InlineData("-")]
    public async Task Bos_ya_da_girmedi_isareti_puansiz_sayilir(string? deger)
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Öğrenci No", "Adı Soyadı", "Puan"],
            ["233301014", "Ahmet Yılmaz", deger]);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Satirlar.Should().ContainSingle().Which.Puan.Should().BeNull();
    }

    [Fact]
    public async Task Sayi_olmayan_deger_satir_numarasiyla_hata_verir()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Öğrenci No", "Adı Soyadı", "Puan"],
            ["233301014", "Ahmet Yılmaz", "seksen"],
            ["233301015", "Ayşe Demir", -5],
            ["233301016", "Mehmet Öz", 70]);

        sonuc.Satirlar.Select(s => s.OgrenciNo).Should().Equal("233301016");
        sonuc.Hatalar.Select(h => h.Satir).Should().Equal(2, 3);
        sonuc.Hatalar[0].Mesaj.Should().Contain("seksen");
    }

    [Fact]
    public async Task Ek_not_sablonu_okunur()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.EkNot,
            ["OGRENCINO", "ADSOYAD", "SINAVNOTU"],
            ["233301014", "AHMET YILMAZ", 90],
            ["233301015", "AYŞE DEMİR", 75.5]);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.DegerSutunu.Should().Be(3);
        sonuc.Satirlar.Select(s => s.Puan).Should().Equal(90m, 75.5m);
    }

    [Fact]
    public async Task Ust_sinirli_liste_okunur_aralik_disi_deger_hata_verir()
    {
        var sonuc = await Oku(DortlukListe,
            ["OGRENCINO", "GANO"],
            ["233301014", "2,60"],
            ["233301015", 2.4],
            ["233301016", 4.5]);

        sonuc.Satirlar.Select(s => s.Puan).Should().Equal(2.60m, 2.4m);
        sonuc.Satirlar[0].AdSoyad.Should().BeEmpty();
        sonuc.Hatalar.Should().ContainSingle().Which.Satir.Should().Be(4);
    }

    [Fact]
    public async Task Deger_sutunu_bulunamazsa_sutunlar_listelenir_secilen_sutunla_okunur()
    {
        object?[][] satirlar =
        [
            ["Öğrenci No", "Adı Soyadı", "Final"],
            ["233301014", "Ahmet Yılmaz", 55],
        ];

        var ilk = await Oku(PuanListesiSecenekleri.SinavPuani, satirlar);

        ilk.SutunSecimiGerekli.Should().BeTrue();
        ilk.Uyarilar.Should().ContainSingle(u => u.Satir == null);
        ilk.Sutunlar.Should().Equal(new SutunBilgisi(1, "Öğrenci No"), new SutunBilgisi(2, "Adı Soyadı"), new SutunBilgisi(3, "Final"));
        ilk.Satirlar.Should().ContainSingle().Which.Puan.Should().BeNull();

        var secilen = await Oku(PuanListesiSecenekleri.SinavPuani with { DegerSutunu = 3 }, satirlar);

        secilen.SutunSecimiGerekli.Should().BeFalse();
        secilen.Satirlar.Should().ContainSingle().Which.Puan.Should().Be(55m);
    }

    [Fact]
    public async Task Basliginda_puan_gecen_tek_sutun_secilir_birden_fazlaysa_secim_istenir()
    {
        var tek = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Öğrenci No", "Adı Soyadı", "Final Puanı"],
            ["233301014", "Ahmet Yılmaz", 55]);
        tek.DegerSutunu.Should().Be(3);

        var cok = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["Öğrenci No", "Adı Soyadı", "Vize Puanı", "Final Puanı"],
            ["233301014", "Ahmet Yılmaz", 40, 55]);
        cok.SutunSecimiGerekli.Should().BeTrue();
        cok.Uyarilar.Should().ContainSingle().Which.Mesaj.Should().Contain("Vize Puanı").And.Contain("Final Puanı");
    }

    [Fact]
    public async Task Ayni_numara_ad_ve_deger_tekrarlanirsa_tek_kayit_sayilir_uyari_verilir()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.EkNot,
            ["OGRENCINO", "ADSOYAD", "SINAVNOTU"],
            ["233301014", "AHMET YILMAZ", 90],
            ["233301014", "Ahmet Yılmaz", 90]);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Satirlar.Should().ContainSingle().Which.SatirNo.Should().Be(2);
        sonuc.Uyarilar.Should().ContainSingle().Which.Satir.Should().Be(3);
    }

    [Fact]
    public async Task Ayni_numara_farkli_adla_gecerse_cakisan_satirlarla_hata_verir()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.EkNot,
            ["OGRENCINO", "ADSOYAD", "SINAVNOTU"],
            ["233301014", "AHMET YILMAZ", 90],
            ["233301014", "MEHMET ÖZ", 90]);

        var hata = sonuc.Hatalar.Should().ContainSingle().Subject;
        hata.Satir.Should().Be(3);
        hata.Mesaj.Should().Contain("2.").And.Contain("3.");
        sonuc.Satirlar.Should().BeEmpty();
    }

    [Fact]
    public async Task Ayni_ogrenci_farkli_degerle_tekrarlanirsa_hata_verir()
    {
        // Ad aynı olsa da hangi değerin geçerli olduğu bilinemez; tek kayıt sayılamaz.
        var sonuc = await Oku(DortlukListe,
            ["OGRENCINO", "GANO"],
            ["233301014", 2.5],
            ["233301014", 3.1]);

        var hata = sonuc.Hatalar.Should().ContainSingle().Subject;
        hata.Satir.Should().Be(3);
        hata.Mesaj.Should().Contain("2.").And.Contain("farklı değer");
        sonuc.Satirlar.Should().BeEmpty();
    }

    [Fact]
    public async Task Excel_olmayan_dosya_hata_doner()
    {
        var sonuc = await _okuyucu.OkuAsync(new MemoryStream([1, 2, 3]), DortlukListe);

        sonuc.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain(".xlsx");
    }

    /// <summary>Açık uçlu kuralı (karar verildi): boş ya da G/GR/GİRMEDİ/- girmedi, 0 girmiş ve 0 almış.</summary>
    [Fact]
    public async Task Gercek_liste_bicimi_bos_ve_girmedi_isaretleri_bos_sifir_puandir()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["OGRENCINO", "ADSOYAD", "SINAVNOTU"],
            [233301001d, "A", null],
            [233301002d, "B", 0],
            [233301003d, "C", "G"],
            [233301004d, "D", "GR"],
            [233301005d, "E", "GİRMEDİ"],
            [233301006d, "F", "-"],
            [233301007d, "G", "72,5"]);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.BaslikSatiri.Should().Be(1);
        sonuc.Satirlar.Select(s => s.OgrenciNo).Should().StartWith(["233301001", "233301002"]);
        sonuc.Satirlar.Select(s => s.Puan).Should().Equal(null, 0m, null, null, null, null, 72.5m);
        sonuc.Satirlar.Select(s => s.DosyaDegeri).Should().Equal(null, 0m, null, null, null, null, 72.5m);
    }

    [Fact]
    public async Task Soru_sutunlarinin_hepsi_bos_ve_isaretliyse_puan_bostur_dosya_degeri_ayri_tasinir()
    {
        var sonuc = await Oku(PuanListesiSecenekleri.SinavPuani,
            ["OGRENCINO", "ADSOYAD", "S1", "S2", "SINAVNOTU"],
            [233301001d, "A", null, "G", null],
            [233301002d, "B", 0, 0, null],
            [233301003d, "C", 7.5, 2, 12]);

        sonuc.Satirlar.Select(s => s.Puan).Should().Equal(null, 0m, 9.5m);
        sonuc.Satirlar[2].DosyaDegeri.Should().Be(12m);
        sonuc.Uyarilar.Should().ContainSingle(u => u.Satir == 4);
    }
}
