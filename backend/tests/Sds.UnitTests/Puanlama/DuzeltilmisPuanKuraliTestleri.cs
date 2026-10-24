using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Puanlama;

namespace Sds.UnitTests.Puanlama;

/// <summary>
/// Düzeltilmiş puan: önce ağırlıklı kalemler, sonra ek puanlar; sonuç [0, Maks] aralığına kırpılır ve tam sayıya yuvarlanır
/// (GEREKSINIMLER §7.4).
/// </summary>
public class DuzeltilmisPuanKuraliTestleri
{
    private static KalemDegeri Agirlikli(decimal agirlik, decimal? deger) => new(EkNotTuru.AgirlikliNot, agirlik, deger);

    private static KalemDegeri EkPuan(decimal? deger) => new(EkNotTuru.EkPuan, null, deger);

    [Fact]
    public void Kalem_yoksa_sinav_puani_aynen_kalir()
    {
        DuzeltilmisPuanKurali.Hesapla(73, [], 100).Should().Be(73);
    }

    [Fact]
    public void Agirlikli_not_sinav_puanini_kalan_agirlikla_carpar()
    {
        // 70 × %70 + 90 × %30 = 49 + 27 = 76
        DuzeltilmisPuanKurali.Hesapla(70, [Agirlikli(30, 90)], 100).Should().Be(76);
    }

    [Fact]
    public void Birden_fazla_agirlikli_kalem_toplanir()
    {
        // 60 × %50 + 80 × %30 + 100 × %20 = 30 + 24 + 20 = 74
        DuzeltilmisPuanKurali.Hesapla(60, [Agirlikli(30, 80), Agirlikli(20, 100)], 100).Should().Be(74);
    }

    [Fact]
    public void Ek_puan_agirliklidan_sonra_eklenir()
    {
        // (70 × %70 + 90 × %30) + 5 = 81 — ek puan ağırlıkla çarpılmaz
        DuzeltilmisPuanKurali.Hesapla(70, [EkPuan(5), Agirlikli(30, 90)], 100).Should().Be(81);
    }

    [Fact]
    public void Negatif_ek_puan_ceza_olarak_duser()
    {
        DuzeltilmisPuanKurali.Hesapla(70, [EkPuan(-5)], 100).Should().Be(65);
    }

    [Fact]
    public void Sonuc_sifir_ile_maks_arasina_kirpilir()
    {
        DuzeltilmisPuanKurali.Hesapla(98, [EkPuan(10)], 100).Should().Be(100);
        DuzeltilmisPuanKurali.Hesapla(3, [EkPuan(-10)], 100).Should().Be(0);
        DuzeltilmisPuanKurali.Hesapla(45, [EkPuan(10)], 50).Should().Be(50);
    }

    [Fact]
    public void Deger_girilmemis_kalem_sifir_sayilir()
    {
        // 80 × %70 + 0 × %30 = 56
        DuzeltilmisPuanKurali.Hesapla(80, [Agirlikli(30, null), EkPuan(null)], 100).Should().Be(56);
    }

    [Fact]
    public void Sonuc_yarim_yukari_tam_sayiya_yuvarlanir()
    {
        // 75 × %70 + 90 × %30 = 52,5 + 27 = 79,5 → 80
        DuzeltilmisPuanKurali.Hesapla(75, [Agirlikli(30, 90)], 100).Should().Be(80);
        // 71 × %85 + 33 × %15 = 60,35 + 4,95 = 65,3 → 65
        DuzeltilmisPuanKurali.Hesapla(71, [Agirlikli(15, 33)], 100).Should().Be(65);
    }

    [Fact]
    public void Agirliklar_toplami_yuz_ise_sinav_puani_nota_katilmaz()
    {
        DuzeltilmisPuanKurali.Hesapla(10, [Agirlikli(60, 80), Agirlikli(40, 50)], 100).Should().Be(68);
    }

    [Fact]
    public void Agirliklar_toplami_yuzu_gecemez()
    {
        FluentActions.Invoking(() => DuzeltilmisPuanKurali.Hesapla(10, [Agirlikli(60, 80), Agirlikli(50, 50)], 100))
            .Should().Throw<IsKuraliHatasi>();
    }
}
