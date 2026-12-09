using FluentAssertions;
using Sds.Domain.Raporlama;

namespace Sds.UnitTests.Raporlama;

/// <summary>
/// TF-BM-SBA-01 formunun hesapları (GEREKSINIMLER §9.3), elle hesaplanmış örnek. Maks. puan 100, 4 soru × 25 puan.
/// <code>
/// No  | Puan        | S1 | S2 | S3 | S4 | Not
/// 001 | 92          | 25 | 25 | 22 | 20 |
/// 002 | 70          | 20 | 20 | 15 | 15 |
/// 003 | 61          | 25 | 16 | 10 | 10 |
/// 004 | 10          |  5 |  5 |  0 |  0 |
/// 005 | Girmedi     |    |    |    |    | istatistiğe katılmaz
/// 006 | 57          | 20 | 17 | 10 | 10 |
/// 007 | 70 (elle)   |  – |  – |  – |  – | soru puanı yok: istatistiğe katılır, soru ortalamasına ve İOK'ya katılmaz
/// </code>
/// Giren 6, girmeyen 1. Ortalama (0–15 dahil) = (92+70+61+10+57+70) / 6 = 360 / 6 = 60.
/// Ortalama (0–15 hariç) = (92+70+61+57+70) / 5 = 350 / 5 = 70.
/// Std. sapma (n−1): sapmalar 32, 10, 1, −50, −3, 10 → kareler 1024+100+1+2500+9+100 = 3734 → √(3734/5) = √746,8 = 27,33.
/// Aralıklar (yüzde = sayı / giren): 88–100: 1 (%16,67) · 66–72: 2 (%33,33) · 60–65: 1 · 55–59: 1 · 0–15: 1 · diğerleri 0.
/// Soru ortalamaları (soru puanı olan 5 öğrenci): S1 95/5 = 19 · S2 83/5 = 16,6 · S3 57/5 = 11,4 · S4 55/5 = 11.
/// İyi kağıt 001 (92), kötü kağıt 004 (10), orta kağıt sınıf ortalamasına (60) en yakın: |61−60| = 1 → 003.
/// </summary>
public class SinavFormuElleHesapTestleri
{
    private static readonly decimal[] SoruPuanlari = [25, 25, 25, 25];

    private static readonly FormOgrencisi[] Ogrenciler =
    [
        new("001", "Bir", 92, 92, [25, 25, 22, 20]),
        new("002", "İki", 70, 70, [20, 20, 15, 15]),
        new("003", "Üç", 61, 61, [25, 16, 10, 10]),
        new("004", "Dört", 10, 10, [5, 5, 0, 0]),
        new("005", "Beş", null, null, null),
        new("006", "Altı", 57, 57, [20, 17, 10, 10]),
        new("007", "Yedi", 70, 70, null),
    ];

    private static SinavFormuHesabi Hesap() =>
        SinavFormuKurali.Hesapla(Ogrenciler, SoruPuanlari, maksPuan: 100, soruBasarilari: [76m, 66.4m, 45.6m, 44m]);

    [Fact]
    public void Istatistikler_duzeltilmis_puandan_ham_ortalama_ham_puani_olanlardan()
    {
        FormOgrencisi[] ogrenciler =
        [
            new("1", "A", 60, 72, [60]), // Proje ile yükseldi
            new("2", "B", 80, 86, [80]),
            new("3", "C", null, 50, null), // yalnız düzeltilmiş puanı elle girildi
        ];

        var h = SinavFormuKurali.Hesapla(ogrenciler, [100], 100, [null]);

        h.Ortalama.Should().Be((72m + 86 + 50) / 3);
        h.HamOrtalama.Should().Be(70);
        h.Iyi!.Puan.Should().Be(86, "İOK kağıtları düzeltilmiş puana göre seçilir");
    }

    [Fact]
    public void Sayilar_ve_ortalamalar_elle_hesapla_ayni()
    {
        var h = Hesap();

        h.Toplam.Should().Be(7);
        h.Giren.Should().Be(6);
        h.Girmeyen.Should().Be(1);
        h.Ortalama.Should().Be(60);
        h.HamOrtalama.Should().Be(60, "örnekte ek not kalemi yok, ham = düzeltilmiş");
        h.OrtalamaDusukHaric.Should().Be(70);
        h.StdSapma!.Value.Should().BeApproximately(27.33m, 0.005m);
    }

    [Fact]
    public void Puan_araliklari_elle_hesapla_ayni()
    {
        var h = Hesap();

        h.Araliklar.Select(a => a.Etiket).Should().Equal("88–100", "80–87", "73–79", "66–72", "60–65", "55–59", "50–54", "16–49", "0–15");
        h.Araliklar.Select(a => a.Sayi).Should().Equal(1, 0, 0, 2, 1, 1, 0, 0, 1);
        h.Araliklar[0].Yuzde!.Value.Should().BeApproximately(16.67m, 0.005m);
        h.Araliklar[3].Yuzde!.Value.Should().BeApproximately(33.33m, 0.005m);
        h.Araliklar[1].Yuzde.Should().Be(0);
    }

    [Fact]
    public void Soru_ortalamalari_yalniz_soru_puani_olanlardan()
    {
        var h = Hesap();

        h.Sorular.Select(s => s.SinifOrtalamasi).Should().Equal(19m, 16.6m, 11.4m, 11m);
        h.Sorular.Select(s => s.Puan).Should().Equal(25m, 25m, 25m, 25m);
        h.Sorular.Select(s => s.Zorluk).Should().Equal(2, 2, 3, 3);
        h.SoruBazliOgrenciSayisi.Should().Be(5);
    }

    [Fact]
    public void Iyi_orta_kotu_kagit_elle_secimle_ayni()
    {
        var h = Hesap();

        h.Iyi!.OgrenciNo.Should().Be("001");
        h.Iyi.Puan.Should().Be(92);
        h.Orta!.OgrenciNo.Should().Be("003");
        h.Orta.Puan.Should().Be(61);
        h.Kotu!.OgrenciNo.Should().Be("004");
        h.Kotu.SoruPuanlari.Should().Equal(5m, 5m, 0m, 0m);
    }

    [Theory]
    [InlineData(100, 1)]
    [InlineData(80, 1)]
    [InlineData(79.99, 2)]
    [InlineData(60, 2)]
    [InlineData(59.9, 3)]
    [InlineData(40, 3)]
    [InlineData(39, 4)]
    [InlineData(20, 4)]
    [InlineData(19.99, 5)]
    [InlineData(0, 5)]
    public void Zorluk_derecesi_dogru_oranina_gore(decimal oran, int beklenen) =>
        SinavFormuKurali.Zorluk(oran, ZorlukEsikleri.Varsayilan).Should().Be(beklenen);

    [Fact]
    public void Basari_hesaplanamayan_sorunun_zorlugu_bos() =>
        SinavFormuKurali.Zorluk(null, ZorlukEsikleri.Varsayilan).Should().BeNull();

    [Theory]
    [InlineData(1, "Çok Kolay")]
    [InlineData(3, "Orta")]
    [InlineData(5, "Çok Zor")]
    public void Zorluk_adlari(int derece, string ad) => SinavFormuKurali.ZorlukAdi(derece).Should().Be(ad);

    [Fact]
    public void Esit_puanda_kucuk_numarali_ogrenci_secilir()
    {
        // Ortalama (50+50+70+30)/4 = 50; iyi: 70; kötü: 30; ortaya iki aday (50) → küçük numara.
        FormOgrencisi[] ogrenciler =
        [
            new("009", "A", 50, 50, [50]),
            new("002", "B", 50, 50, [50]),
            new("005", "C", 70, 70, [70]),
            new("007", "D", 30, 30, [30]),
        ];

        var h = SinavFormuKurali.Hesapla(ogrenciler, [100], 100, [50m]);

        h.Orta!.OgrenciNo.Should().Be("002");
        h.Iyi!.OgrenciNo.Should().Be("005");
        h.Kotu!.OgrenciNo.Should().Be("007");
    }

    [Fact]
    public void Maks_puani_100_olmayan_sinav_araliklarda_100e_olceklenir()
    {
        // Maks 50: 44 → 88 (88–100), 40 → 80 (80–87), 7 → 14 (0–15, hariç ortalamaya girmez).
        FormOgrencisi[] ogrenciler = [new("1", "A", 44, 44, null), new("2", "B", 40, 40, null), new("3", "C", 7, 7, null)];

        var h = SinavFormuKurali.Hesapla(ogrenciler, [50], 50, [null]);

        h.Araliklar.Select(a => a.Sayi).Should().Equal(1, 1, 0, 0, 0, 0, 0, 0, 1);
        h.Ortalama.Should().Be(91m / 3);
        h.OrtalamaDusukHaric.Should().Be(42);
        h.Iyi.Should().BeNull("soru puanı olan öğrenci yok");
        h.Sorular.Single().SinifOrtalamasi.Should().BeNull();
        h.Sorular.Single().Zorluk.Should().BeNull();
    }

    [Fact]
    public void Kimse_girmediyse_degerler_bos()
    {
        var h = SinavFormuKurali.Hesapla([new FormOgrencisi("1", "A", null, null, null)], [100], 100, [null]);

        h.Giren.Should().Be(0);
        h.Ortalama.Should().BeNull();
        h.HamOrtalama.Should().BeNull();
        h.OrtalamaDusukHaric.Should().BeNull();
        h.StdSapma.Should().BeNull();
        h.Araliklar.Should().OnlyContain(a => a.Sayi == 0 && a.Yuzde == null);
        h.Orta.Should().BeNull();
    }
}
