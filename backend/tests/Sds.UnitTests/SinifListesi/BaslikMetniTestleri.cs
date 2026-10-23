using FluentAssertions;
using Sds.Application.Ortak;

namespace Sds.UnitTests.SinifListesi;

public class BaslikMetniTestleri
{
    [Theory]
    [InlineData("Öğr. No", "OGRNO")]
    [InlineData("ÖĞRENCİ NO", "OGRENCINO")]
    [InlineData("öğrenci numarası", "OGRENCINUMARASI")]
    [InlineData("Adı Soyadı", "ADISOYADI")]
    [InlineData("ADI SOYADI", "ADISOYADI")]
    [InlineData("İsim", "ISIM")]
    [InlineData("  Sınav\nNotu ", "SINAVNOTU")]
    [InlineData("S 1", "S1")]
    [InlineData("Ş Ç Ğ Ü", "SCGU")]
    [InlineData(null, "")]
    public void Baslik_turkce_harflerden_ve_noktalamadan_arindirilir(string? ham, string beklenen)
    {
        BaslikMetni.Normallestir(ham).Should().Be(beklenen);
    }
}
