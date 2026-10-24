using FluentAssertions;
using Sds.Domain.Eslestirme;

namespace Sds.UnitTests.Eslestirme;

public class BenzerNumaraKuraliTestleri
{
    [Theory]
    [InlineData("003311079", "203311079", 0)]
    [InlineData("233301014", "233301015", 8)]
    [InlineData("233301014", "233381014", 4)]
    public void Ayni_uzunlukta_tek_hanesi_farkli_numaralar_benzerdir(string a, string b, int hane)
    {
        BenzerNumaraKurali.FarkliHane(a, b).Should().Be(hane);
        BenzerNumaraKurali.BenzerMi(b, a).Should().BeTrue();
    }

    [Theory]
    [InlineData("233301014", "233301014")]
    [InlineData("233301014", "233301041")]
    [InlineData("23330101", "233301014")]
    [InlineData("BOS-01", "BOS-02")]
    [InlineData("23330101X", "233301014")]
    [InlineData("", "")]
    public void Ayni_iki_haneden_fazla_farkli_ya_da_rakam_disi_numaralar_benzer_degildir(string a, string b)
    {
        BenzerNumaraKurali.BenzerMi(a, b).Should().BeFalse();
    }
}
