using FluentAssertions;
using Sds.Domain.Optik;

namespace Sds.UnitTests.Optik;

public class OptikFormatAyariTestleri
{
    [Fact]
    public void Varsayilan_ayar_gereksinimdeki_konumlari_kullanir_ve_gecerlidir()
    {
        var ayar = OptikFormatAyari.Varsayilan;

        ayar.OgrenciNo.Should().Be(new AlanAraligi(0, 8));
        ayar.SinavTuru.Should().Be(new AlanAraligi(9, 9));
        ayar.AdSoyad.Should().Be(new AlanAraligi(10, 30));
        ayar.Kitapcik.Should().Be(new AlanAraligi(31, 31));
        ayar.CevapBaslangic.Should().Be(32);
        ayar.CevapBitis.Should().BeNull();
        ayar.Dogrula().Should().BeEmpty();
    }

    [Fact]
    public void Alan_uzunlugu_bitis_dahil_hesaplanir()
    {
        new AlanAraligi(0, 8).Uzunluk.Should().Be(9);
        new AlanAraligi(31, 31).Uzunluk.Should().Be(1);
    }

    [Fact]
    public void Bitisi_baslangictan_kucuk_alan_gecersizdir()
    {
        var ayar = OptikFormatAyari.Varsayilan with { AdSoyad = new AlanAraligi(30, 10) };

        ayar.Dogrula().Should().ContainSingle().Which.Should().Contain("Ad Soyad");
    }

    [Fact]
    public void Negatif_baslangic_gecersizdir()
    {
        var ayar = OptikFormatAyari.Varsayilan with { OgrenciNo = new AlanAraligi(-1, 8) };

        ayar.Dogrula().Should().Contain(h => h.Contains("Öğrenci No"));
    }

    [Fact]
    public void Kesisen_alanlar_gecersizdir()
    {
        var ayar = OptikFormatAyari.Varsayilan with { Kitapcik = new AlanAraligi(30, 31) };

        ayar.Dogrula().Should().ContainSingle()
            .Which.Should().Contain("Ad Soyad").And.Contain("Kitapçık");
    }

    [Fact]
    public void Cevap_alani_baska_alanla_kesisemez()
    {
        var ayar = OptikFormatAyari.Varsayilan with { CevapBaslangic = 31 };

        ayar.Dogrula().Should().ContainSingle()
            .Which.Should().Contain("Kitapçık").And.Contain("Cevaplar");
    }

    [Fact]
    public void Cevap_bitisi_baslangictan_once_olamaz()
    {
        var ayar = OptikFormatAyari.Varsayilan with { CevapBitis = 20 };

        ayar.Dogrula().Should().Contain(h => h.Contains("Cevaplar"));
    }

    [Fact]
    public void Sinav_turu_alani_opsiyoneldir()
    {
        var ayar = OptikFormatAyari.Varsayilan with { SinavTuru = null };

        ayar.Dogrula().Should().BeEmpty();
    }

    [Fact]
    public void Cevaplar_sinirli_ise_soru_sayisi_alan_uzunlugudur()
    {
        (OptikFormatAyari.Varsayilan with { CevapBitis = 56 }).SabitSoruSayisi.Should().Be(25);
        OptikFormatAyari.Varsayilan.SabitSoruSayisi.Should().BeNull();
    }
}
