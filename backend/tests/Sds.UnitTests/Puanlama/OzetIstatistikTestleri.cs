using ClosedXML.Excel;
using FluentAssertions;
using Sds.Domain.Puanlama;

namespace Sds.UnitTests.Puanlama;

/// <summary>Not düzenleme özet istatistikleri; std. sapma örneklemdir (Excel STDSAPMA / STDEV.S, GEREKSINIMLER §7.4).</summary>
public class OzetIstatistikTestleri
{
    [Fact]
    public void Ortalama_medyan_en_yuksek_en_dusuk_hesaplanir()
    {
        var o = OzetIstatistik.Hesapla(6, [70, 40, 90, 60]);

        o.Toplam.Should().Be(6);
        o.Giren.Should().Be(4);
        o.Ortalama.Should().Be(65);
        o.Medyan.Should().Be(65);
        o.EnYuksek.Should().Be(90);
        o.EnDusuk.Should().Be(40);
    }

    [Fact]
    public void Tek_sayida_puanda_medyan_ortadaki_degerdir()
    {
        OzetIstatistik.Hesapla(3, [90, 10, 50]).Medyan.Should().Be(50);
    }

    /// <summary>Beklenen değerler örneklem formülüyle (n−1; Excel STDSAPMA / STDEV.S) dışarıda hesaplandı.</summary>
    [Theory]
    [InlineData(new[] { 2, 4, 4, 4, 5, 5, 7, 9 }, 2.138089935)]
    [InlineData(new[] { 70, 40, 90, 60 }, 20.81665999)]
    [InlineData(new[] { 100, 100 }, 0.0)]
    [InlineData(new[] { 55, 73, 81, 12, 99, 64, 47 }, 27.77203115)]
    public void Standart_sapma_excel_stdev_s_ile_ayni_cikar(int[] puanlar, double excel)
    {
        var o = OzetIstatistik.Hesapla(puanlar.Length, puanlar.Select(p => (decimal)p).ToList());

        ((double)o.StdSapma!.Value).Should().BeApproximately(excel, 1e-8);
    }

    /// <summary>
    /// ClosedXML'in formül motoruyla karşılaştırma. Motor STDEV.S'i hesaplamıyor; Excel'de STDEV, STDEV.S ve STDSAPMA aynı
    /// örneklem formülüdür.
    /// </summary>
    [Theory]
    [InlineData(new[] { 2, 4, 4, 4, 5, 5, 7, 9 })]
    [InlineData(new[] { 55, 73, 81, 12, 99, 64, 47 })]
    [InlineData(new[] { 33, 67, 67, 100, 0, 58 })]
    public void Standart_sapma_elektronik_tablodaki_stdev_s_formuluyle_ayni_cikar(int[] puanlar)
    {
        using var kitap = new XLWorkbook();
        var sayfa = kitap.AddWorksheet("S");
        for (var i = 0; i < puanlar.Length; i++)
        {
            sayfa.Cell(i + 1, 1).Value = puanlar[i];
        }

        sayfa.Cell(1, 2).FormulaA1 = $"STDEV(A1:A{puanlar.Length})";
        var tablo = sayfa.Cell(1, 2).GetDouble();

        var o = OzetIstatistik.Hesapla(puanlar.Length, puanlar.Select(p => (decimal)p).ToList());

        ((double)o.StdSapma!.Value).Should().BeApproximately(tablo, 1e-9);
    }

    [Fact]
    public void Standart_sapma_populasyon_degil_orneklemdir()
    {
        // Popülasyon std. sapması (STDEV.P) bu dizide tam 2'dir; örneklem 2,138...
        OzetIstatistik.Hesapla(8, [2, 4, 4, 4, 5, 5, 7, 9]).StdSapma.Should().NotBe(2);
    }

    [Fact]
    public void Tek_ogrenci_girdiyse_std_sapma_sifirdir()
    {
        OzetIstatistik.Hesapla(5, [80]).StdSapma.Should().Be(0);
    }

    [Fact]
    public void Kimse_girmediyse_degerler_bostur()
    {
        var o = OzetIstatistik.Hesapla(5, []);

        o.Giren.Should().Be(0);
        o.Ortalama.Should().BeNull();
        o.Medyan.Should().BeNull();
        o.StdSapma.Should().BeNull();
        o.EnYuksek.Should().BeNull();
        o.EnDusuk.Should().BeNull();
    }
}
