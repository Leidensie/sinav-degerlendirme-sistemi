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
