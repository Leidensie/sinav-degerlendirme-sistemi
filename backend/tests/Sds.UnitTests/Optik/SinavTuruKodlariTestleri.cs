using FluentAssertions;
using Sds.Domain.Dersler;
using Sds.Domain.Optik;

namespace Sds.UnitTests.Optik;

public class SinavTuruKodlariTestleri
{
    [Fact]
    public void Sinav_turu_uyusan_ya_da_bos_kayitlar_uyari_vermez()
    {
        SinavTuruKodlari.Varsayilan.UyusmazlikUyarilari(["1", "1", null, " "], SinavTuru.Vize).Should().BeEmpty();
    }

    [Fact]
    public void Baska_sinav_turu_isaretli_kayitlar_uyaridir()
    {
        var uyarilar = SinavTuruKodlari.Varsayilan.UyusmazlikUyarilari(["1", "1", "2", "9"], SinavTuru.Final);

        uyarilar.Should().Equal(
            "2 kayıtta sınav türü 'Vize' (1) işaretli, ancak bu sınav 'Final'. Doğru dosyayı yüklediğinizden emin olun.",
            "1 kayıtta sınav türü alanı tanımsız bir değer içeriyor ('9').");
    }
}

public class SinavTuruKodlariDogrulamaTestleri
{
    private static readonly AlanAraligi TekHane = new(18, 18);

    [Fact]
    public void Varsayilan_gecerli() => SinavTuruKodlari.Varsayilan.Dogrula(TekHane).Should().BeEmpty();

    [Fact]
    public void Ayni_kod_iki_sinava_verilemez() =>
        SinavTuruKodlari.Olustur(new Dictionary<SinavTuru, string> { [SinavTuru.Vize] = "1", [SinavTuru.Final] = "1", [SinavTuru.Butunleme] = "3" }, TekHane, out _)
            .Should().ContainSingle().Which.Should().Contain("birden fazla");

    [Fact]
    public void Kod_alan_uzunlugunu_asamaz_ve_bos_olamaz()
    {
        var k = SinavTuruKodlari.Olustur(new Dictionary<SinavTuru, string> { [SinavTuru.Vize] = "10", [SinavTuru.Final] = " ", [SinavTuru.Butunleme] = "3" }, TekHane, out var kodlar);

        kodlar.Should().BeNull();

        k.Should().HaveCount(2);
    }

    [Fact]
    public void Gecerli_kodlar_ters_cevrilip_saklanir()
    {
        var hatalar = SinavTuruKodlari.Olustur(new Dictionary<SinavTuru, string> { [SinavTuru.Vize] = "V", [SinavTuru.Final] = "F", [SinavTuru.Butunleme] = "B" }, TekHane, out var kodlar);

        hatalar.Should().BeEmpty();
        kodlar!.Kodlar["F"].Should().Be(SinavTuru.Final);
    }
}
