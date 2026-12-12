using FluentAssertions;
using Sds.Domain;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Optik;

namespace Sds.UnitTests.YapayZeka;

/// <summary>
/// Kitapçıklar arası şık eşlemesi (GEREKSINIMLER-v2 §8b): B kitapçığındaki sorunun şıkları A kitapçığındaki karşılığının şıklarına çevrilir.
/// "CABD": B'nin A şıkkı = A'nın C şıkkı, B'nin B'si = A'nın A'sı… Puanlama kendi anahtarıyla yapılır; şık dağılımı A adlarıyla birleşir.
/// </summary>
public class SikEslemeTestleri
{
    [Theory]
    [InlineData('A', "CABD", 'C')]
    [InlineData('D', "CABD", 'D')]
    [InlineData('B', null, 'B')]
    [InlineData('-', "CABD", '-')]
    [InlineData('E', "CABD", 'E')]
    public void Sik_A_adina_cevrilir(char sik, string? esleme, char beklenen) => SikEslemeKurali.Cevir(sik, esleme).Should().Be(beklenen);

    [Fact]
    public void Coklu_dogru_siklar_cevrilip_siralanir() => SikEslemeKurali.CevirSiklar("AD", "CABD").Should().Be("CD");

    [Fact]
    public void Gecerli_esleme_buyuk_harfe_cevrilir_bos_birakilabilir()
    {
        var sonuc = SikEslemeKurali.Denetle("B", [" cabd ", null, "", "BAEDC"], 4);

        sonuc.Should().Equal("CABD", null, null, "BAEDC");
    }

    [Theory]
    [InlineData("AAB")]
    [InlineData("ABF")]
    [InlineData("A")]
    [InlineData("ABCDEA")]
    [InlineData("ACD")]
    public void Permutasyon_olmayan_esleme_reddedilir(string esleme)
    {
        var denetle = () => SikEslemeKurali.Denetle("B", [esleme], 1);
        denetle.Should().Throw<IsKuraliHatasi>().WithMessage("*B kitapçığının 1. sorusu*");
    }

    [Fact]
    public void Uzunluk_soru_sayisiyla_ayni_olmali()
    {
        var denetle = () => SikEslemeKurali.Denetle("C", ["AB"], 2);
        denetle.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Sik_eslemesi_olunca_dagilim_A_adlariyla_tek_grupta_birlesir()
    {
        // A kitapçığında soru 1'in doğrusu C. B kitapçığında aynı soru 2. sırada, şıkları "CABD" ile karışık: B'deki doğru şık A (= A'nın C'si).
        var a1 = new CevapAyrintisi(1, 1, 'C', "C", 5);
        var a2 = new CevapAyrintisi(1, 1, 'A', "C", 5);
        var b1 = new CevapAyrintisi(1, 2, 'A', "A", 5, "CABD"); // doğru, A adıyla C
        var b2 = new CevapAyrintisi(1, 2, 'B', "A", 5, "CABD"); // yanlış, A adıyla A

        var soru = SinavAnalizKurali.Sorular([5], [("A", [a1]), ("A", [a2]), ("B", [b1]), ("B", [b2])]).Single();

        soru.DogruSayisi.Should().Be(2);
        var dagilim = soru.Siklar.Should().ContainSingle().Subject;
        dagilim.Kitapcik.Should().Be("A");
        dagilim.DogruSiklar.Should().Be("C");
        dagilim.Sayilar['C'].Should().Be(2);
        dagilim.Sayilar['A'].Should().Be(2);
        dagilim.OgrenciSayisi.Should().Be(4);
    }

    [Fact]
    public void Sik_eslemesi_eksikse_kitapcik_bazinda_kalir()
    {
        var a1 = new CevapAyrintisi(1, 1, 'C', "C", 5);
        var b1 = new CevapAyrintisi(1, 2, 'A', "A", 5);

        var soru = SinavAnalizKurali.Sorular([5], [("A", [a1]), ("B", [b1])]).Single();

        soru.Siklar.Select(s => s.Kitapcik).Should().Equal("A", "B");
        soru.Siklar[1].Sayilar['A'].Should().Be(1);
        _ = CevapKurali.Bos;
    }
}
