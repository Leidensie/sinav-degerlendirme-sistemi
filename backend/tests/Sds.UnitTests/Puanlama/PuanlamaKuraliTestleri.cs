using FluentAssertions;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Puanlama;

/// <summary>Ham puan = Σ (doğru cevaplanan sorunun puanı) (GEREKSINIMLER §7.4).</summary>
public class PuanlamaKuraliTestleri
{
    private static List<AnahtarSorusu> Anahtar(string dogrular, params decimal[] puanlar) =>
        dogrular.Split(' ').Select((d, i) => new AnahtarSorusu(i + 1, d, puanlar.Length > 0 ? puanlar[i] : 20)).ToList();

    [Fact]
    public void Dogru_cevaplanan_sorularin_puanlari_toplanir()
    {
        PuanlamaKurali.HamPuan("ABCDE", Anahtar("A B C D E")).Should().Be(100);
        PuanlamaKurali.HamPuan("ABDDA", Anahtar("A B C D E")).Should().Be(60);
        PuanlamaKurali.HamPuan("EEEEA", Anahtar("A B C D E")).Should().Be(0);
    }

    [Fact]
    public void Bos_ve_gecersiz_cevap_puan_almaz()
    {
        PuanlamaKurali.HamPuan("A-C--", Anahtar("A B C D E")).Should().Be(40);
    }

    [Fact]
    public void Coklu_dogruda_dogru_siklardan_biri_yeterlidir_tum_siklar_dogruysa_soru_iptaldir()
    {
        var anahtar = Anahtar("A B CD D ABCDE");

        PuanlamaKurali.HamPuan("ABDDC", anahtar).Should().Be(100);
        PuanlamaKurali.HamPuan("ABCD-", anahtar).Should().Be(80);
    }

    [Fact]
    public void Elle_girilen_soru_puanlari_kullanilir()
    {
        PuanlamaKurali.HamPuan("ABXXX", Anahtar("A B C D E", 10, 30, 20, 20, 20)).Should().Be(40);
    }

    [Fact]
    public void Cevap_dizisi_anahtardan_kisa_ya_da_uzunsa_fazlasi_yok_sayilir()
    {
        PuanlamaKurali.HamPuan("AB", Anahtar("A B C D E")).Should().Be(40);
        PuanlamaKurali.HamPuan("ABCDEAAAA", Anahtar("A B C D E")).Should().Be(100);
    }

    [Fact]
    public void Dinamik_puanda_ham_puan_ondalikli_doner_yuvarlama_cagirandadir()
    {
        var anahtar = Enumerable.Range(1, 30).Select(i => new AnahtarSorusu(i, "A", 100m / 30)).ToList();

        var ham = PuanlamaKurali.HamPuan(new string('A', 22) + new string('B', 8), anahtar);

        ham.Should().BeApproximately(73.333m, 0.001m);
        PuanYuvarlama.TamSayiya(ham).Should().Be(73);
    }
}
