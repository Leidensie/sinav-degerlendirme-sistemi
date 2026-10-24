using FluentAssertions;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

public class PuanYuvarlamaTestleri
{
    [Theory]
    [InlineData("72.5", 73)]
    [InlineData("72.49", 72)]
    [InlineData("72.51", 73)]
    [InlineData("0.5", 1)]
    [InlineData("99.5", 100)]
    [InlineData("0", 0)]
    [InlineData("100", 100)]
    public void Sinav_puani_en_yakin_tam_sayiya_yarim_yukari_yuvarlanir(string puan, int beklenen)
    {
        PuanYuvarlama.TamSayiya(decimal.Parse(puan, System.Globalization.CultureInfo.InvariantCulture)).Should().Be(beklenen);
    }

    [Fact]
    public void Dinamik_puanlarin_toplamindaki_hesaplama_artigi_sonucu_degistirmez()
    {
        var soruPuani = 100m / 30;

        PuanYuvarlama.TamSayiya(soruPuani * 30).Should().Be(100);
        PuanYuvarlama.TamSayiya(soruPuani * 15).Should().Be(50);
        // Tam değeri 12,5 olan toplam, 1/3 artığı yüzünden 12,4999... çıksa da yarım yukarı gider.
        PuanYuvarlama.TamSayiya(Enumerable.Repeat(100m / 3, 3).Sum() - 87.5m).Should().Be(13);
    }

    [Fact]
    public void Gosterim_iki_hanedir()
    {
        PuanYuvarlama.Gosterim(100m / 30).Should().Be(3.33m);
        PuanYuvarlama.Gosterim(2.005m).Should().Be(2.01m);
    }
}
