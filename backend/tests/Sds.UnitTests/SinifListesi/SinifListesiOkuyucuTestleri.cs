using FluentAssertions;
using Sds.Infrastructure.Dosyalar;
using Sds.UnitTests.Sahte;

namespace Sds.UnitTests.SinifListesi;

public class SinifListesiOkuyucuTestleri
{
    private readonly SinifListesiOkuyucu _okuyucu = new();

    [Fact]
    public async Task Obis_benzeri_listede_baslik_satiri_bulunur_ad_ve_soyad_birlestirilir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["T.C. SELÇUK ÜNİVERSİTESİ"],
            ["BIL101 Programlamaya Giriş"],
            [],
            ["Sıra No", "Öğrenci No", "Adı", "Soyadı", "Bölüm"],
            ["1", "233301014", "Ahmet", "YILMAZ", "Bilgisayar"],
            ["2", "233301015", "Ayşe Nur", "ÇELİK", "Bilgisayar"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.BaslikSatiri.Should().Be(4);
        sonuc.SayfaAdi.Should().Be("Liste");
        sonuc.Ogrenciler.Should().BeEquivalentTo(new[]
        {
            new { SatirNo = 5, OgrenciNo = "233301014", AdSoyad = "Ahmet YILMAZ" },
            new { SatirNo = 6, OgrenciNo = "233301015", AdSoyad = "Ayşe Nur ÇELİK" },
        }, o => o.WithStrictOrdering());
    }

    [Fact]
    public async Task Tek_sutunda_ad_soyad_okunur_bosluklar_sadelestirilir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["Numara", "ADI SOYADI"],
            ["233301014", "  ŞEYMA   GÜNEŞ "]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Should().ContainSingle().Which.AdSoyad.Should().Be("ŞEYMA GÜNEŞ");
    }

    [Fact]
    public async Task Sira_numarasi_olan_No_sutunu_yerine_ogrenci_numarasi_sutunu_secilir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["No", "Öğrenci Numarası", "Ad Soyad"],
            [1, "233301014", "Ahmet Yılmaz"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Should().ContainSingle().Which.OgrenciNo.Should().Be("233301014");
    }

    [Fact]
    public async Task Sadece_No_basligi_varsa_o_kullanilir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["No", "Ad Soyad"],
            ["233301014", "Ahmet Yılmaz"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Should().ContainSingle().Which.OgrenciNo.Should().Be("233301014");
    }

    [Fact]
    public async Task Numaralar_metin_olarak_okunur_bastaki_sifirlar_korunur()
    {
        using var dosya = ExcelYardimcisi.Olustur(kitap =>
        {
            var s = kitap.AddWorksheet("Liste");
            ExcelYardimcisi.SatirlariYaz(s,
                ["Öğrenci No", "Adı Soyadı"],
                ["003311079", "Metin Hücre"],
                [3311080, "Sıfır Biçimli Sayı"],
                [233301014, "Genel Biçimli Sayı"]);
            s.Cell(3, 1).Style.NumberFormat.Format = "000000000";
        });

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Select(o => o.OgrenciNo).Should().Equal("003311079", "003311080", "233301014");
    }

    [Fact]
    public async Task Bos_satirlar_atlanir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["Öğrenci No", "Adı Soyadı"],
            ["233301014", "Ahmet Yılmaz"],
            [],
            [null, "  "],
            ["233301015", "Ayşe Demir"],
            []);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Ogrenciler.Select(o => o.SatirNo).Should().Equal(2, 5);
    }

    [Fact]
    public async Task Baslik_ilk_15_satirda_yoksa_hata_verir()
    {
        var satirlar = Enumerable.Range(1, 15).Select(i => new object?[] { $"Açıklama {i}" })
            .Append(["Öğrenci No", "Adı Soyadı"])
            .Append(["233301014", "Ahmet Yılmaz"])
            .ToArray();
        using var dosya = ExcelYardimcisi.Olustur(satirlar);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Should().BeEmpty();
        sonuc.BaslikSatiri.Should().BeNull();
        sonuc.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain("Başlık satırı bulunamadı");
    }

    [Fact]
    public async Task Ad_sutunu_olmayan_baslik_kabul_edilmez()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["Öğrenci No", "Bölüm"],
            ["233301014", "Bilgisayar"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain("Başlık satırı bulunamadı");
    }

    [Fact]
    public async Task Gecersiz_ve_bos_numara_satir_numarasiyla_hata_verir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["Öğrenci No", "Adı Soyadı"],
            ["233301014", "Ahmet Yılmaz"],
            ["23330A015", "Ayşe Demir"],
            [null, "Mehmet Öz"],
            ["233301017", "Zeynep Kaya"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Select(o => o.OgrenciNo).Should().Equal("233301014", "233301017");
        sonuc.Hatalar.Select(h => h.Satir).Should().Equal(3, 4);
        sonuc.Hatalar[0].Mesaj.Should().Contain("23330A015");
    }

    [Fact]
    public async Task Ayni_numara_ve_ayni_ad_tek_kayit_sayilir_uyari_verilir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["Öğrenci No", "Adı Soyadı"],
            ["233301014", "Ahmet Yılmaz"],
            ["233301015", "Ayşe Demir"],
            ["233301014", "AHMET  YILMAZ"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Ogrenciler.Select(o => o.SatirNo).Should().Equal(2, 3);
        var uyari = sonuc.Uyarilar.Should().ContainSingle().Subject;
        uyari.Satir.Should().Be(4);
        uyari.Mesaj.Should().Contain("233301014").And.Contain("2. satır").And.Contain("tek kayıt");
    }

    [Fact]
    public async Task Ayni_numara_farkli_adla_gecerse_cakisan_satirlarla_hata_verir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["Öğrenci No", "Adı Soyadı"],
            ["233301014", "Ahmet Yılmaz"],
            ["233301015", "Ayşe Demir"],
            ["233301014", "Mehmet Öz"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Uyarilar.Should().BeEmpty();
        var hata = sonuc.Hatalar.Should().ContainSingle().Subject;
        hata.Satir.Should().Be(4);
        hata.Mesaj.Should().Contain("233301014").And.Contain("2.").And.Contain("4.")
            .And.Contain("Ahmet Yılmaz").And.Contain("Mehmet Öz");
        sonuc.Ogrenciler.Select(o => o.OgrenciNo).Should().NotContain("233301014");
    }

    [Fact]
    public async Task Adi_bos_ogrenci_uyariyla_alinir()
    {
        using var dosya = ExcelYardimcisi.Olustur(
            ["Öğrenci No", "Adı Soyadı"],
            ["233301014", null]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Should().ContainSingle();
        sonuc.Uyarilar.Should().ContainSingle().Which.Satir.Should().Be(2);
    }

    [Fact]
    public async Task Baslik_ikinci_sayfadaysa_o_sayfa_okunur()
    {
        using var dosya = ExcelYardimcisi.Olustur(kitap =>
        {
            kitap.AddWorksheet("Kapak").Cell(1, 1).SetValue("Sınıf listesi ekte");
            ExcelYardimcisi.SatirlariYaz(kitap.AddWorksheet("Öğrenciler"),
                ["Öğrenci No", "Adı Soyadı"],
                ["233301014", "Ahmet Yılmaz"]);
        });

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.SayfaAdi.Should().Be("Öğrenciler");
        sonuc.Ogrenciler.Should().ContainSingle();
    }

    [Fact]
    public async Task Ogrencisi_olmayan_liste_hata_verir()
    {
        using var dosya = ExcelYardimcisi.Olustur(["Öğrenci No", "Adı Soyadı"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain("öğrenci bulunamadı");
    }

    [Fact]
    public async Task Excel_olmayan_dosya_istisna_firlatmadan_hata_doner()
    {
        using var dosya = new MemoryStream("bu bir excel dosyası değil"u8.ToArray());

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Should().BeEmpty();
        sonuc.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain(".xlsx");
    }

    [Fact]
    public async Task Formul_hucresinin_hesaplanmis_degeri_okunur()
    {
        using var dosya = ExcelYardimcisi.Olustur(kitap =>
        {
            var s = kitap.AddWorksheet("Liste");
            ExcelYardimcisi.SatirlariYaz(s, ["Öğrenci No", "Adı", "Soyadı"], [null, "Ahmet", "Yılmaz"]);
            s.Cell(2, 1).FormulaA1 = "\"2333\"&\"01014\"";
        });

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Should().ContainSingle().Which.OgrenciNo.Should().Be("233301014");
    }

    [Fact]
    public async Task Uzun_sayisal_numara_bilimsel_gosterime_donusmez()
    {
        using var dosya = ExcelYardimcisi.Olustur(["Öğrenci No", "Adı Soyadı"], [123456789012d, "Uzun Numara"]);

        var sonuc = await _okuyucu.OkuAsync(dosya);

        sonuc.Ogrenciler.Should().ContainSingle().Which.OgrenciNo.Should().Be("123456789012");
    }

    [Fact]
    public async Task Gercek_bicimli_liste_okunur_sayi_hucresindeki_numara_dokuz_hane_metindir()
    {
        // TestVerisi/sinif-listesi-gercek-bicim.xlsx: hocanın verdiği dosyanın biçimi (1. satırda OGRENCINO, ADSOYAD, SINAVNOTU (boş),
        // numaralar Genel biçimli sayı hücresi), adlar sahte.
        await using var dosya = File.OpenRead(Path.Combine("TestVerisi", "sinif-listesi-gercek-bicim.xlsx"));

        var sonuc = await new SinifListesiOkuyucu().OkuAsync(dosya);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Uyarilar.Should().BeEmpty();
        sonuc.BaslikSatiri.Should().Be(1);
        sonuc.Ogrenciler.Select(o => (o.SatirNo, o.OgrenciNo, o.AdSoyad)).Should().Equal(
            (2, "203301005", "İLKER ŞAHİN"),
            (3, "233301001", "AYŞE YILDIZ"),
            (4, "233301002", "ÇAĞLAR ÖZTÜRK"),
            (5, "233301008", "ZEYNEP EKİN"),
            (6, "233301009", "MURAT DEMİRCİ"),
            (7, "233301010", "FATMA ARSLAN"),
            (8, "233301047", "GÜLŞEN KOÇ"));
    }
}
