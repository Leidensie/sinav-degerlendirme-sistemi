using FluentAssertions;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Puanlama;

public class AcikUcluPuanKuraliTestleri
{
    private static readonly IReadOnlyList<decimal> OnarPuan = [10, 10, 10, 10, 10, 10, 10, 10, 10, 10];

    [Fact]
    public void Yalniz_sinav_notu_varsa_ham_puan_odur_soru_bazli_degildir()
    {
        var p = new AcikUcluPuan(null, 72.5m);

        p.Girdi.Should().BeTrue();
        p.SoruBazli.Should().BeFalse();
        p.Toplam.Should().Be(72.5m);
        PuanYuvarlama.TamSayiya(p.Toplam!.Value).Should().Be(73);
    }

    [Fact]
    public void Soru_puanlari_varsa_ham_puan_toplamlaridir_ondalik_kabul_edilir_bos_soru_sifirdir()
    {
        var p = new AcikUcluPuan([7.5m, 10, null, 0, 5.5m], 30);

        p.SoruBazli.Should().BeTrue();
        p.Toplam.Should().Be(23);
        AcikUcluPuanKurali.UyusmazlikUyarisi(p).Should().Be("SINAVNOTU (30) soru puanlarının toplamıyla (23) uyuşmuyor; soru puanlarının toplamı kullanıldı.");
    }

    [Fact]
    public void Sinav_notu_toplamla_ayniysa_ya_da_bossa_uyari_yoktur()
    {
        AcikUcluPuanKurali.UyusmazlikUyarisi(new AcikUcluPuan([7.5m, 2.5m], 10)).Should().BeNull();
        AcikUcluPuanKurali.UyusmazlikUyarisi(new AcikUcluPuan([7.5m, 2.5m], null)).Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void Bos_hucre_girmedi_sifir_girdi_sayilir(int? notu)
    {
        var p = new AcikUcluPuan(null, notu);

        p.Girdi.Should().Be(notu is not null);
        if (notu is not null)
        {
            p.Toplam.Should().Be(0);
        }
    }

    [Fact]
    public void Soru_sutunlarinin_hepsi_bossa_sinav_notu_kullanilir_o_da_bossa_girmedi()
    {
        new AcikUcluPuan([null, null], null).Girdi.Should().BeFalse();
        var yalnizNot = new AcikUcluPuan([null, null], 40);
        yalnizNot.Girdi.Should().BeTrue();
        yalnizNot.SoruBazli.Should().BeFalse();
        yalnizNot.Toplam.Should().Be(40);
        new AcikUcluPuan([0, null], null).Toplam.Should().Be(0, "0 yazan soru girmiş sayılır");
    }

    [Fact]
    public void Soru_puani_tam_puani_asamaz_toplam_maksimumu_asamaz()
    {
        AcikUcluPuanKurali.Hatalar(new AcikUcluPuan([10, 10.5m, 9.5m, 10, 10, 10, 10, 10, 10, 10], null), OnarPuan, 100)
            .Should().Equal("S2 puanı (10,5) sorunun tam puanını (10) aşıyor.");
        AcikUcluPuanKurali.Hatalar(new AcikUcluPuan(null, 101), OnarPuan, 100)
            .Should().Equal("Toplam puan (101) maksimum puanı (100) aşıyor.");
        AcikUcluPuanKurali.Hatalar(new AcikUcluPuan(null, 100), OnarPuan, 100).Should().BeEmpty();
    }

    [Fact]
    public void Soru_sayisi_sinavla_uyusmalidir()
    {
        AcikUcluPuanKurali.Hatalar(new AcikUcluPuan([5, 5], null), OnarPuan, 100)
            .Should().Equal("Listede 2 soru puanı var, sınav 10 soruluk.");
    }

    [Fact]
    public void Dinamik_tam_puanda_iki_haneli_yazim_tam_puan_sayilir()
    {
        var ucte = CevapAnahtariKurali.DinamikPuanlar(100, 3);

        AcikUcluPuanKurali.Hatalar(new AcikUcluPuan([33.33m, 33.34m, 33.33m], null), ucte, 100).Should().BeEmpty();
        AcikUcluPuanKurali.Hatalar(new AcikUcluPuan([33.35m, 0, 0], null), ucte, 100).Should().ContainSingle();
    }

    [Fact]
    public void Negatif_puan_hatadir()
    {
        AcikUcluPuanKurali.Hatalar(new AcikUcluPuan([-1, 5], null), [10, 10], 20).Should().Contain("S1 puanı negatif olamaz (-1).");
    }
}
