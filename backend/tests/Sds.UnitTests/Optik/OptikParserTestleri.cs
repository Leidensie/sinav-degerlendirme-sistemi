using System.Text;
using FluentAssertions;
using Sds.Application.Optik;
using Sds.Domain;
using Sds.Domain.Optik;
using Sds.Infrastructure.Dosyalar;

namespace Sds.UnitTests.Optik;

public class OptikParserTestleri
{
    private static readonly OptikFormatAyari Varsayilan = OptikFormatAyari.Varsayilan;
    private readonly OptikParser _parser = new();

    static OptikParserTestleri() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    /// <summary>Varsayılan (gerçek) düzende satır: no 0–8, tür 18, kitapçık 20, ad 21–41, cevaplar 42+.</summary>
    private static string Satir(string no, string ad, string kitapcik, string cevaplar, string tur = "1") =>
        no.PadRight(9) + new string(' ', 9) + tur.PadRight(1) + " " + kitapcik.PadRight(1) + ad.PadRight(21) + cevaplar;

    private Task<OptikOkumaSonucu> Ayristir(string metin, OptikFormatAyari? ayar = null, Encoding? kodlama = null) =>
        Ayristir((kodlama ?? new UTF8Encoding(false)).GetBytes(metin), ayar);

    private Task<OptikOkumaSonucu> Ayristir(byte[] bayt, OptikFormatAyari? ayar = null) =>
        _parser.AyristirAsync(new MemoryStream(bayt), ayar ?? Varsayilan);

    [Fact]
    public async Task Alanlar_varsayilan_ayardaki_konumlardan_okunur()
    {
        var sonuc = await Ayristir(Satir("233301014", "AHMET YILMAZ", "B", "ABCDEABCDE"));

        sonuc.Hatalar.Should().BeEmpty();
        var kayit = sonuc.Kayitlar.Should().ContainSingle().Subject;
        kayit.SatirNo.Should().Be(1);
        kayit.OgrenciNo.Should().Be("233301014");
        kayit.NumaraBos.Should().BeFalse();
        kayit.SinavTuru.Should().Be("1");
        kayit.AdSoyad.Should().Be("AHMET YILMAZ");
        kayit.Kitapcik.Should().Be("B");
        kayit.Cevaplar.Should().Be("ABCDEABCDE");
        sonuc.SoruSayisi.Should().Be(10);
    }

    [Fact]
    public async Task Gereksinim_dokumanindaki_ornek_satir_varsayilan_ayarla_okunur()
    {
        // GEREKSINIMLER §7.1
        var sonuc = await Ayristir("233301014         1 AAHMET YILMAZ         AAEEEABCDD");

        var kayit = sonuc.Kayitlar.Should().ContainSingle().Subject;
        kayit.OgrenciNo.Should().Be("233301014");
        kayit.SinavTuru.Should().Be("1");
        kayit.AdSoyad.Should().Be("AHMET YILMAZ");
        kayit.Kitapcik.Should().Be("A");
        kayit.Cevaplar.Should().Be("AAEEEABCDD");
    }

    [Fact]
    public async Task Alan_konumlari_ayardan_gelir_koda_gomulu_degildir()
    {
        // Kitapçık başta, numara 2–10, ad 12–25, cevaplar 30–34 (sonrası yok sayılır).
        var ayar = new OptikFormatAyari(
            OgrenciNo: new AlanAraligi(2, 10),
            AdSoyad: new AlanAraligi(12, 25),
            Kitapcik: new AlanAraligi(0, 0),
            SinavTuru: null,
            CevapBaslangic: 30,
            CevapBitis: 34);
        var satir = "A " + "203311079" + " " + "ZEYNEP KAYA".PadRight(14) + "XXXX" + "EDCBA" + "AAAAA";

        var sonuc = await Ayristir(satir, ayar);

        var kayit = sonuc.Kayitlar.Should().ContainSingle().Subject;
        kayit.OgrenciNo.Should().Be("203311079");
        kayit.AdSoyad.Should().Be("ZEYNEP KAYA");
        kayit.Kitapcik.Should().Be("A");
        kayit.SinavTuru.Should().BeNull();
        kayit.Cevaplar.Should().Be("EDCBA");
        sonuc.SoruSayisi.Should().Be(5);
    }

    [Fact]
    public async Task Gecersiz_ayar_is_kurali_hatasi_verir()
    {
        var ayar = Varsayilan with { Kitapcik = new AlanAraligi(30, 31) };

        var islem = () => Ayristir(Satir("233301014", "AHMET YILMAZ", "A", "ABCDE"), ayar);

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("*çakışıyor*");
    }

    [Fact]
    public async Task Bastaki_sifirlar_korunur()
    {
        var sonuc = await Ayristir(Satir("003311079", "ALİ VELİ", "A", "AB"));

        sonuc.Kayitlar[0].OgrenciNo.Should().Be("003311079");
    }

    [Fact]
    public async Task Cevaplar_normallestirilir_kucuk_harf_buyur_gecersizler_bos_olur()
    {
        var sonuc = await Ayristir(Satir("233301014", "AHMET YILMAZ", "a", "aB* eF1"));

        sonuc.Kayitlar[0].Cevaplar.Should().Be("AB--E--");
        sonuc.Kayitlar[0].Kitapcik.Should().Be("A");
    }

    [Fact]
    public async Task Soru_sayisi_en_uzun_cevaptan_onerilir_kisa_satirlar_bos_ile_tamamlanir()
    {
        var metin = string.Join("\n",
            Satir("233301014", "AHMET YILMAZ", "A", "ABCDE"),
            Satir("233301015", "AYŞE DEMİR", "A", "AB   "),  // sondaki boşluklar sayılmaz
            Satir("233301016", "MEHMET ÖZ", "A", "ABC"));

        var sonuc = await Ayristir(metin);

        sonuc.SoruSayisi.Should().Be(5);
        sonuc.Kayitlar.Select(k => k.Cevaplar).Should().Equal("ABCDE", "AB---", "ABC--");
    }

    [Fact]
    public async Task Cevap_bitisi_ayarliysa_soru_sayisi_sabittir_fazlasi_yok_sayilir()
    {
        var ayar = Varsayilan with { CevapBitis = Varsayilan.CevapBaslangic + 3 };

        var sonuc = await Ayristir(Satir("233301014", "AHMET YILMAZ", "A", "ABCDEEEE") + "\n" +
                                   Satir("233301015", "AYŞE DEMİR", "A", "AB"), ayar);

        sonuc.SoruSayisi.Should().Be(4);
        sonuc.Kayitlar.Select(k => k.Cevaplar).Should().Equal("ABCD", "AB--");
    }

    [Fact]
    public async Task Numarasi_bos_kayitlara_sirali_gecici_numara_verilir_ve_bildirilir()
    {
        var metin = string.Join("\r\n",
            Satir("233301014", "AHMET YILMAZ", "A", "ABCDE"),
            Satir("", "AYŞE DEMİR", "A", "ABCDE"),
            Satir("*********", "MEHMET ÖZ", "B", "ABCDE"));

        var sonuc = await Ayristir(metin);

        sonuc.Kayitlar.Select(k => k.OgrenciNo).Should().Equal("233301014", "BOS-01", "BOS-02");
        sonuc.Kayitlar.Select(k => k.NumaraBos).Should().Equal(false, true, true);
        sonuc.BosNumaraSayisi.Should().Be(2);
        sonuc.Uyarilar.Should().Contain(u => u.Satir == null &&
            u.Mesaj == "2 adet numarası boş kayıt tespit edildi ve otomatik olarak tanımlandı.");
        sonuc.Hatalar.Should().BeEmpty();
    }

    [Fact]
    public async Task Cevap_anahtari_satiri_otomatik_ayiklanmaz_her_satir_kayittir()
    {
        var metin = Satir("999999999", "CEVAP ANAHTARI", "A", "ABCDE") + "\n" +
                    Satir("233301014", "AHMET YILMAZ", "A", "ABCDA");

        var sonuc = await Ayristir(metin);

        sonuc.Kayitlar.Should().HaveCount(2);
        sonuc.Kayitlar[0].AdSoyad.Should().Be("CEVAP ANAHTARI");
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public async Task Bos_satirlar_atlanir_satir_numarasi_dosyadaki_konumdur(string satirSonu)
    {
        var metin = string.Join(satirSonu,
            Satir("233301014", "AHMET YILMAZ", "A", "ABCDE"),
            "",
            "    ",
            Satir("233301015", "AYŞE DEMİR", "A", "ABCDE"),
            "");

        var sonuc = await Ayristir(metin);

        sonuc.Kayitlar.Select(k => k.SatirNo).Should().Equal(1, 4);
        sonuc.Hatalar.Should().BeEmpty();
    }

    [Fact]
    public async Task Kisa_satir_satir_numarasiyla_hata_verir_digerleri_okunur()
    {
        var metin = Satir("233301014", "AHMET YILMAZ", "A", "ABCDE") + "\n" +
                    "233301015AYSE" + "\n" +
                    Satir("233301016", "MEHMET ÖZ", "A", "ABCDE");

        var sonuc = await Ayristir(metin);

        sonuc.Kayitlar.Select(k => k.SatirNo).Should().Equal(1, 3);
        var hata = sonuc.Hatalar.Should().ContainSingle().Subject;
        hata.Satir.Should().Be(2);
        hata.Mesaj.Should().Contain("kısa");
    }

    [Fact]
    public async Task Kisa_satirin_okunabilen_numarasi_ve_adi_hatali_satir_olarak_doner()
    {
        var metin = Satir("233301014", "AHMET YILMAZ", "A", "ABCDE") + "\n" +
                    "233301015         1 AAYŞE KAYA" + "\n" +
                    "                  1 AVELİ" + "\n" +
                    "23330X016";

        var sonuc = await Ayristir(metin);

        sonuc.HataliSatirlar.Select(h => (h.SatirNo, h.OgrenciNo, h.AdSoyad)).Should().Equal(
            (2, "233301015", "AYŞE KAYA"),
            (3, null, "VELİ"),
            (4, null, null));
        sonuc.HataliSatirlar.Should().OnlyContain(h => h.Mesaj.Contains("kısa"));
        sonuc.Hatalar.Should().HaveCount(3);
    }

    [Fact]
    public async Task Bos_dosya_hata_verir()
    {
        var sonuc = await Ayristir("\r\n  \r\n");

        sonuc.Kayitlar.Should().BeEmpty();
        sonuc.Hatalar.Should().ContainSingle().Which.Satir.Should().BeNull();
    }

    [Fact]
    public async Task Ayni_numara_iki_kez_gecerse_uyarilir()
    {
        var metin = Satir("233301014", "AHMET YILMAZ", "A", "ABCDE") + "\n" +
                    Satir("233301014", "AHMET YILMAZ", "A", "ABCDE");

        var sonuc = await Ayristir(metin);

        sonuc.Kayitlar.Should().HaveCount(2);
        sonuc.Uyarilar.Should().ContainSingle(u => u.Satir == 2).Which.Mesaj.Should().Contain("1. satır");
    }

    [Fact]
    public async Task Gecersiz_karakterli_numara_ve_bos_kitapcik_uyarilir()
    {
        var metin = Satir("2333*1014", "AHMET YILMAZ", " ", "ABCDE");

        var sonuc = await Ayristir(metin);

        var kayit = sonuc.Kayitlar.Should().ContainSingle().Subject;
        kayit.OgrenciNo.Should().Be("2333*1014");
        kayit.NumaraBos.Should().BeFalse();
        kayit.Kitapcik.Should().BeNull();
        sonuc.Uyarilar.Should().HaveCount(2).And.OnlyContain(u => u.Satir == 1);
    }

    // --- Karakter kodlaması ---

    private const string TurkceAd = "ÇİĞDEM ŞAHİN ığüşöçÖ"; // 20 karakter, ad alanına (21) sığar;

    [Fact]
    public async Task Windows_1254_turkce_karakterler_dogru_okunur()
    {
        var bayt = Encoding.GetEncoding(1254).GetBytes(Satir("233301014", TurkceAd, "A", "ABCDE"));

        var sonuc = await Ayristir(bayt);

        sonuc.Kodlama.Should().Be("Windows-1254");
        sonuc.Kayitlar[0].AdSoyad.Should().Be(TurkceAd);
        sonuc.Kayitlar[0].Kitapcik.Should().Be("A");
        sonuc.Kayitlar[0].Cevaplar.Should().Be("ABCDE");
    }

    [Fact]
    public async Task Bomsuz_utf8_turkce_karakterler_dogru_okunur_ve_konumlar_kaymaz()
    {
        var bayt = new UTF8Encoding(false).GetBytes(Satir("233301014", TurkceAd, "B", "EDCBA"));

        var sonuc = await Ayristir(bayt);

        sonuc.Kodlama.Should().Be("UTF-8");
        sonuc.Kayitlar[0].AdSoyad.Should().Be(TurkceAd);
        sonuc.Kayitlar[0].Kitapcik.Should().Be("B");
        sonuc.Kayitlar[0].Cevaplar.Should().Be("EDCBA");
    }

    [Fact]
    public async Task Bomlu_utf8_okunur_bom_ilk_alana_karismaz()
    {
        var bayt = new UTF8Encoding(true).GetPreamble()
            .Concat(new UTF8Encoding(false).GetBytes(Satir("233301014", TurkceAd, "A", "ABCDE")))
            .ToArray();

        var sonuc = await Ayristir(bayt);

        sonuc.Kodlama.Should().Be("UTF-8 (BOM)");
        sonuc.Kayitlar[0].OgrenciNo.Should().Be("233301014");
        sonuc.Kayitlar[0].AdSoyad.Should().Be(TurkceAd);
    }

    [Fact]
    public async Task Yalnizca_ascii_icerik_utf8_kabul_edilir()
    {
        var sonuc = await Ayristir(Encoding.ASCII.GetBytes(Satir("233301014", "AHMET YILMAZ", "A", "ABCDE")));

        sonuc.Kodlama.Should().Be("UTF-8");
        sonuc.Kayitlar.Should().ContainSingle();
    }

    [Fact]
    public async Task Anahtar_numarali_satirlar_isaretlenir_bos_ad_ve_tekrar_icin_uyari_verilmez()
    {
        var metin = string.Join("\r\n",
            Satir("000000000", "", "A", "ABCDE", tur: ""),
            Satir("000000000", "", "B", "EDCBA", tur: ""),
            Satir("233301014", "AHMET YILMAZ", "A", "ABCDA"));

        var sonuc = await Ayristir(metin);

        sonuc.Kayitlar.Select(k => k.AnahtarSatiri).Should().Equal(true, true, false);
        sonuc.AnahtarSatiriSayisi.Should().Be(2);
        sonuc.Kayitlar[0].SinavTuru.Should().BeNull();
        sonuc.Uyarilar.Should().BeEmpty();
        sonuc.Hatalar.Should().BeEmpty();
    }

    [Fact]
    public async Task Satir_sonu_bosluklari_soru_sayilmaz_soru_sayisi_anahtar_satirlarindan_onerilir()
    {
        // Gerçek dosyada satırlar 100 soruluk alanın sonuna kadar boşlukla dolu; bir öğrenci 25. sorudan sonrasına da işaretlemiş.
        var metin = string.Join("\r\n",
            Satir("000000000", "", "A", new string('A', 25), tur: "").PadRight(142),
            Satir("233301014", "AHMET YILMAZ", "A", new string('B', 27)).PadRight(142),
            Satir("233301015", "AYŞE DEMİR", "A", new string('C', 20)).PadRight(142));

        var sonuc = await Ayristir(metin);

        sonuc.SoruSayisi.Should().Be(25);
        sonuc.Kayitlar.Select(k => k.Cevaplar).Should().Equal(new string('A', 25), new string('B', 25), new string('C', 20) + "-----");
    }

    [Fact]
    public async Task Okunamayan_haneli_numara_hata_sayilmaz_uyari_verilir()
    {
        var sonuc = await Ayristir(Satir("2433120 5", "KEMAL ARSLAN", "B", "ABCDE"));

        sonuc.Hatalar.Should().BeEmpty();
        var kayit = sonuc.Kayitlar.Should().ContainSingle().Subject;
        kayit.OgrenciNo.Should().Be("2433120 5");
        kayit.NumaraBos.Should().BeFalse();
        sonuc.Uyarilar.Should().ContainSingle().Which.Should().Be(new DosyaMesaji(1,
            "Öğrenci numarasında okunamayan hane var ('2433120 5'); eşleştirme adımında benzer numara önerilir."));
    }

    [Fact]
    public async Task Gercek_bicimli_ornek_dosya_okunur()
    {
        // TestVerisi/optik-gercek-bicim.txt: hocanın verdiği dosyanın biçimi (UTF-8, BOM yok, CRLF, satırlar 142 karaktere boşlukla dolu,
        // son satır kırpık ve satır sonu yok), adlar sahte.
        var sonuc = await Ayristir(await File.ReadAllBytesAsync(Path.Combine("TestVerisi", "optik-gercek-bicim.txt")));

        sonuc.Kodlama.Should().Be("UTF-8");
        sonuc.Hatalar.Should().BeEmpty();
        sonuc.SoruSayisi.Should().Be(25);
        sonuc.Kayitlar.Should().HaveCount(8);
        sonuc.Kayitlar.Where(k => k.AnahtarSatiri).Select(k => (k.SatirNo, k.Kitapcik, k.Cevaplar)).Should().Equal(
            (1, "A", "ABCDEABCDEABCDEABCDEABCDE"),
            (2, "B", "EDCBAEDCBAEDCBAEDCBAEDCBA"));
        var ogrenciler = sonuc.Kayitlar.Where(k => !k.AnahtarSatiri).ToList();
        ogrenciler.Select(k => k.OgrenciNo).Should().Equal("233301001", "233301002", "223301005", "2333010 7", "233301008", "233301009");
        ogrenciler.Select(k => k.AdSoyad).Should().Equal("AYŞE YILDIZ", "ÇAĞLAR ÖZTÜRK", "İLKER ŞAHİN", "GÜLŞEN KOÇ", "ZEYNEP EKİN", "MURAT DEMİRCİ");
        ogrenciler.Should().OnlyContain(k => k.SinavTuru == "1");
        ogrenciler[1].Cevaplar.Should().StartWith("-----");
        ogrenciler[^1].Cevaplar.Should().EndWith("----------", "son satırın kırpılmış boş cevapları");
        sonuc.Uyarilar.Should().ContainSingle().Which.Satir.Should().Be(6);
    }

    [Theory]
    [InlineData("24331204 ")]
    [InlineData(" 43312045")]
    [InlineData("2433120 5")]
    public async Task Numara_alani_kirpilmaz_bastaki_ve_sondaki_bosluk_da_okunamayan_hanedir(string ham)
    {
        var sonuc = await Ayristir(Satir(ham, "KEMAL ARSLAN", "A", "ABCDE"));

        var kayit = sonuc.Kayitlar.Should().ContainSingle().Subject;
        kayit.OgrenciNo.Should().Be(ham).And.HaveLength(9);
        kayit.NumaraBos.Should().BeFalse();
        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Uyarilar.Should().ContainSingle().Which.Mesaj.Should().Contain("okunamayan hane");
    }

    [Fact]
    public async Task Numara_alani_tamamen_bossa_gecici_numara_verilir()
    {
        var sonuc = await Ayristir(Satir("         ", "KEMAL ARSLAN", "A", "ABCDE"));

        sonuc.Kayitlar.Single().OgrenciNo.Should().Be("BOS-01");
        sonuc.Kayitlar.Single().NumaraBos.Should().BeTrue();
    }
}

/// <summary>Optik Form Ayarları önizlemesindeki örnek satırlar gerçek düzendedir: varsayılan ayarla gerçek parser doğru okur.</summary>
public class OptikOrnekSatirlariTestleri
{
    [Fact]
    public async Task Ornek_satirlar_varsayilan_ayarla_okunur()
    {
        var metin = string.Join("\r\n", OptikOrnekSatirlari.Satirlar);

        var sonuc = await new OptikParser().AyristirAsync(new MemoryStream(new UTF8Encoding(false).GetBytes(metin)), OptikFormatAyari.Varsayilan);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Kayitlar.Should().HaveCount(4);
        sonuc.Kayitlar[0].AnahtarSatiri.Should().BeTrue();
        sonuc.Kayitlar[1].Should().Match<OptikKaydi>(k => k.OgrenciNo == "233301014" && k.AdSoyad == "ÖRNEK ÖĞRENCİ" && k.Kitapcik == "A" && k.SinavTuru == "1");
        sonuc.Kayitlar[2].OgrenciNo.Should().Be("2333010 7", "okunamayan hane korunur");
        sonuc.Kayitlar[3].NumaraBos.Should().BeTrue();
        sonuc.SoruSayisi.Should().Be(25, "anahtar satırının uzunluğundan");
        OptikOrnekSatirlari.Satirlar.Should().OnlyContain(s => s.Length == OptikOrnekSatirlari.SatirUzunlugu);
    }
}
