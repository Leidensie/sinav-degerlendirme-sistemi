using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.YapayZeka;

/// <summary>Soru kitapçığından ayrıştırılan sorular (GEREKSINIMLER-v2 §8a): denetim ve cevap anahtarına dönüşüm.</summary>
public class KitapcikMetniTestleri
{
    private static SoruMetni Soru(int no, string? dogru = "A", decimal? puan = 5, bool okunamadi = false) =>
        new(no, $"Soru {no}?", new Dictionary<string, string> { ["A"] = "x", ["B"] = "y", ["C"] = "z", ["D"] = "t" }, dogru, puan, okunamadi);

    [Fact]
    public void Gecerli_sorular_numara_sirasiyla_kaydedilir()
    {
        var sonuc = KitapcikMetniKurali.Denetle("A", [Soru(2), Soru(1, "cd")]);

        sonuc.Select(s => s.SoruNo).Should().Equal(1, 2);
        sonuc[0].DogruCevap.Should().Be("CD");
    }

    [Fact]
    public void Numaralar_birden_baslayip_ardisik_olmali()
    {
        var denetle = () => KitapcikMetniKurali.Denetle("A", [Soru(1), Soru(3)]);
        denetle.Should().Throw<IsKuraliHatasi>().WithMessage("*1'den başlayıp ardışık*");
    }

    [Fact]
    public void Dogru_cevap_seceneklerde_olmali()
    {
        var denetle = () => KitapcikMetniKurali.Denetle("A", [Soru(1, "E")]);
        denetle.Should().Throw<IsKuraliHatasi>().WithMessage("*1. sorusunun doğru cevabı*");
    }

    [Fact]
    public void Okunamayan_soru_metinsiz_olabilir_ama_puani_negatif_olamaz()
    {
        var okunamayan = new SoruMetni(1, "", new Dictionary<string, string>(), null, null, true);
        KitapcikMetniKurali.Denetle("A", [okunamayan]).Should().ContainSingle();

        var bos = () => KitapcikMetniKurali.Denetle("A", [okunamayan with { Okunamadi = false }]);
        bos.Should().Throw<IsKuraliHatasi>().WithMessage("*metni boş*");
        var negatif = () => KitapcikMetniKurali.Denetle("A", [Soru(1, puan: -1)]);
        negatif.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Bos_liste_reddedilir()
    {
        var denetle = () => KitapcikMetniKurali.Denetle("A", []);
        denetle.Should().Throw<IsKuraliHatasi>();
    }
}
