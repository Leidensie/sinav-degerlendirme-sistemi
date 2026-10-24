using FluentAssertions;
using Sds.Domain;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.OgrenmeCiktilari;

public class CiktiKurallariTestleri
{
    private static IReadOnlyList<SoruPuani> Puanlar(params (int No, decimal P, decimal A)[] s) => s.Select(x => new SoruPuani(x.No, x.P, x.A)).ToList();

    [Fact]
    public void Ogrenci_basarisi_alinan_bolu_toplam_puan()
    {
        var sorular = Puanlar((1, 10, 10), (2, 20, 0), (3, 30, 30), (4, 40, 40));

        CiktiBasariKurali.OgrenciBasarisi(sorular, new HashSet<int> { 1, 2, 3 }).Should().Be(40m / 60 * 100);
    }

    [Fact]
    public void Acik_uclu_kismi_puan_da_hesaplanir()
    {
        var sorular = Puanlar((1, 10, 7.5m), (2, 10, 2.5m));

        CiktiBasariKurali.OgrenciBasarisi(sorular, new HashSet<int> { 1, 2 }).Should().Be(50);
    }

    [Fact]
    public void Soru_baglanmamis_ciktinin_basarisi_hesaplanamaz_sifir_degildir()
    {
        CiktiBasariKurali.OgrenciBasarisi(Puanlar((1, 10, 10)), new HashSet<int>()).Should().BeNull();
        CiktiBasariKurali.Sinif([null, null], 50).Should().Be(new CiktiBasarisi(null, null, 0, 0));
    }

    [Fact]
    public void Ulasan_esik_dahil_sayilir()
    {
        var sonuc = CiktiBasariKurali.Sinif([50m, 49.99m, 100m, 0m], 50);

        sonuc.UlasanSayisi.Should().Be(2);
        sonuc.UlasanOrani.Should().Be(50);
        sonuc.Ortalama.Should().Be(199.99m / 4);
    }

    [Fact]
    public void Basari_orani_esik_ve_ustu()
    {
        SinavAnalizKurali.BasariOrani([60, 59, 100, 30], 60).Should().Be(50);
        SinavAnalizKurali.BasariOrani([], 60).Should().BeNull();
    }

    [Fact]
    public void Puan_dagilimi_maks_puana_oranla_ve_100_son_aralikta()
    {
        SinavAnalizKurali.PuanDagilimi([0, 9, 10, 55, 99, 100], 100).Should().Equal(2, 1, 0, 0, 0, 1, 0, 0, 0, 2);
        SinavAnalizKurali.PuanDagilimi([25, 50], 50).Should().Equal(0, 0, 0, 0, 0, 1, 0, 0, 0, 1);
    }

    [Fact]
    public void Kitapcik_eslemesi_permutasyon_olmali()
    {
        KitapcikEslemeKurali.Denetle("B", [2, 1, 3], 3).Should().Equal(2, 1, 3);
        var eksik = () => KitapcikEslemeKurali.Denetle("B", [2, 1], 3);
        eksik.Should().Throw<IsKuraliHatasi>().WithMessage("*Tüm hücreleri doldurun*");
        var tekrar = () => KitapcikEslemeKurali.Denetle("B", [2, 2, 3], 3);
        tekrar.Should().Throw<IsKuraliHatasi>().WithMessage("*2. sorusu birden fazla*");
        var aralik = () => KitapcikEslemeKurali.Denetle("C", [0, 1, 2], 3);
        aralik.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Iptal_edilen_soruda_bos_cevap_puan_almaz_isaretleyen_alir()
    {
        var anahtar = new List<AnahtarSorusu> { new(1, "ABCDE", 50), new(2, "B", 50) };

        var cevaplar = KitapcikEslemeKurali.ANumarasina("D-", anahtar, null);
        cevaplar[0].Dogru.Should().BeTrue();
        cevaplar[1].Alinan.Should().Be(0);
        KitapcikEslemeKurali.ANumarasina("-B", anahtar, null)[0].Alinan.Should().Be(0);
    }

    [Fact]
    public void Puan_farki_olan_eslemeler_bulunur()
    {
        var a = new List<AnahtarSorusu> { new(1, "A", 10), new(2, "B", 20) };
        var b = new List<AnahtarSorusu> { new(1, "B", 20), new(2, "A", 20) };

        KitapcikEslemeKurali.PuanFarklari(a, b, [2, 1]).Should().Equal((2, 1));
    }

    [Theory]
    [InlineData("Problem çözer.", "problem   ÇÖZER")]
    [InlineData("Veri yapılarını açıklar", "Veri Yapilarini Açıklar!")]
    public void Ayni_metin_karsilastirmasi_harf_bosluk_noktalama_duyarsiz(string a, string b) =>
        CiktiMetni.KarsilastirmaAnahtari(a).Should().Be(CiktiMetni.KarsilastirmaAnahtari(b));

    [Fact]
    public void Cikti_metni_bosluklari_temizlenir_bos_reddedilir()
    {
        CiktiMetni.Denetle("  Problem \n çözer ").Should().Be("Problem çözer");
        var bos = () => CiktiMetni.Denetle("   ");
        bos.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Katalog_metni_duzeltilince_kimlik_degismez()
    {
        var cikti = new OgrenmeCiktisi("BIL101", "Problem cozer", Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        var id = cikti.Id;

        cikti.MetniGuncelle("Problem çözer", DateTimeOffset.UnixEpoch.AddDays(1));

        cikti.Id.Should().Be(id);
        cikti.Aciklama.Should().Be("Problem çözer");
    }
}

public class YonelmeEkiTestleri
{
    [Theory]
    [InlineData(1, "'e")]
    [InlineData(2, "'ye")]
    [InlineData(4, "'e")]
    [InlineData(6, "'ya")]
    [InlineData(9, "'a")]
    [InlineData(10, "'a")]
    [InlineData(12, "'ye")]
    [InlineData(20, "'ye")]
    [InlineData(30, "'a")]
    [InlineData(70, "'e")]
    [InlineData(100, "'e")]
    public void Sayinin_okunusuna_gore(int sayi, string ek) => TurkceMetin.YonelmeEki(sayi).Should().Be(ek);
}
