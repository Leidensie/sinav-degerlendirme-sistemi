using FluentAssertions;
using Sds.Domain.Optik;

namespace Sds.UnitTests.Optik;

public class CevapKuraliTestleri
{
    [Theory]
    [InlineData('A', 'A')]
    [InlineData('E', 'E')]
    [InlineData('c', 'C')]
    [InlineData(' ', CevapKurali.Bos)]
    [InlineData('*', CevapKurali.Bos)]
    [InlineData('F', CevapKurali.Bos)]
    [InlineData('1', CevapKurali.Bos)]
    [InlineData('-', CevapKurali.Bos)]
    public void Yalnizca_A_E_gecerlidir_kucuk_harf_buyutulur(char ham, char beklenen)
    {
        CevapKurali.Normallestir(ham).Should().Be(beklenen);
    }

    [Fact]
    public void Cevap_dizisi_karakter_karakter_normallestirilir()
    {
        CevapKurali.Normallestir("Ab* eX").Should().Be("AB--E-");
    }

    [Fact]
    public void Cevap_dizisi_istenen_uzunluga_bos_ile_tamamlanir()
    {
        CevapKurali.Normallestir("AB", 5).Should().Be("AB---");
        CevapKurali.Normallestir("ABCDE", 3).Should().Be("ABC");
    }
}
