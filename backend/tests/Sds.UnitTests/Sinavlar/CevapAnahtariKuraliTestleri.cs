using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

public class CevapAnahtariKuraliTestleri
{
    private static KitapcikGirdisi Kitapcik(string harf, string metin, params decimal[] puanlar) =>
        new(harf, null, AnahtarMetni.Ayristir(metin, cokluDogru: true).Cevaplar, puanlar);

    private static CevapAnahtariGirdisi Girdi(
        int soru = 5, bool dinamik = true, bool coklu = false, decimal maks = 100, params KitapcikGirdisi[] kitapciklar) =>
        new(maks, soru, kitapciklar.Length, dinamik, coklu, kitapciklar);

    [Fact]
    public void Dinamik_puanda_maksimum_puan_sorulara_esit_dagitilir()
    {
        var g = CevapAnahtariKurali.YapiyiDenetle(Girdi(kitapciklar: Kitapcik("A", "ABCDE")));

        g.Kitapciklar[0].Puanlar.Should().AllBeEquivalentTo(20m);
        CevapAnahtariKurali.DinamikPuanlar(100, 30).Should().AllBeEquivalentTo(100m / 30).And.HaveCount(30);
    }

    [Fact]
    public void Dinamik_puanda_gelen_puanlar_yok_sayilir()
    {
        var g = CevapAnahtariKurali.YapiyiDenetle(Girdi(kitapciklar: Kitapcik("A", "ABCDE", 1, 2, 3, 4, 5)));

        g.Kitapciklar[0].Puanlar.Should().AllBeEquivalentTo(20m);
    }

    [Fact]
    public void Siklar_normallesir()
    {
        var k = new KitapcikGirdisi("A", null, ["dc", "a", "", "E", "b"], []);

        CevapAnahtariKurali.YapiyiDenetle(Girdi(coklu: true, kitapciklar: k)).Kitapciklar[0].Cevaplar
            .Should().Equal("CD", "A", "", "E", "B");
    }

    [Theory]
    [InlineData(0, 5, 1, "Maksimum puan")]
    [InlineData(1001, 5, 1, "Maksimum puan")]
    [InlineData(100, 0, 1, "Soru sayısı")]
    [InlineData(100, 201, 1, "Soru sayısı")]
    [InlineData(100, 5, 5, "Kitapçık sayısı")]
    public void Ust_satir_sinirlari_denetlenir(decimal maks, int soru, int kitapcik, string hata)
    {
        var kitapciklar = "ABCDE"[..kitapcik].Select(h => new KitapcikGirdisi(h.ToString(), null, Enumerable.Repeat("A", soru).ToList(), []))
            .ToArray();

        var act = () => CevapAnahtariKurali.YapiyiDenetle(new CevapAnahtariGirdisi(maks, soru, kitapcik, true, false, kitapciklar));

        act.Should().Throw<IsKuraliHatasi>().WithMessage($"{hata}*");
    }

    [Fact]
    public void Kitapciklar_sirayla_A_B_olmali_cevap_sayisi_soru_sayisini_tutmali()
    {
        var yanlisHarf = () => CevapAnahtariKurali.YapiyiDenetle(Girdi(kitapciklar: [Kitapcik("A", "ABCDE"), Kitapcik("C", "ABCDE")]));
        var kisa = () => CevapAnahtariKurali.YapiyiDenetle(Girdi(kitapciklar: Kitapcik("A", "ABCD")));
        var gecersiz = () => CevapAnahtariKurali.YapiyiDenetle(Girdi(kitapciklar: new KitapcikGirdisi("A", null, ["A", "B", "F", "D", "E"], [])));

        yanlisHarf.Should().Throw<IsKuraliHatasi>().WithMessage("Kitapçıklar A, B olmalıdır.");
        kisa.Should().Throw<IsKuraliHatasi>().WithMessage("A kitapçığında 4 cevap var, soru sayısı 5.");
        gecersiz.Should().Throw<IsKuraliHatasi>().WithMessage("Geçersiz şık*");
    }

    [Fact]
    public void Ayni_optik_satiri_iki_kitapcigin_anahtari_olamaz()
    {
        var a = Kitapcik("A", "ABCDE") with { KaynakSatirNo = 1 };
        var b = Kitapcik("B", "ABCDE") with { KaynakSatirNo = 1 };

        var act = () => CevapAnahtariKurali.YapiyiDenetle(Girdi(kitapciklar: [a, b]));

        act.Should().Throw<IsKuraliHatasi>().WithMessage("Aynı optik satırı*");
    }

    [Fact]
    public void Elle_puanlar_sinirli_ve_en_fazla_iki_ondaliklidir()
    {
        var negatif = () => CevapAnahtariKurali.YapiyiDenetle(Girdi(dinamik: false, kitapciklar: Kitapcik("A", "ABCDE", 50, 50, 10, -10, 0)));
        var ucHane = () => CevapAnahtariKurali.YapiyiDenetle(Girdi(dinamik: false, kitapciklar: Kitapcik("A", "ABCDE", 20, 20, 20, 20, 19.995m)));
        var eksik = () => CevapAnahtariKurali.YapiyiDenetle(Girdi(dinamik: false, kitapciklar: Kitapcik("A", "ABCDE", 50, 50)));

        negatif.Should().Throw<IsKuraliHatasi>().WithMessage("Soru puanları 0 ile 100 arasında*");
        ucHane.Should().Throw<IsKuraliHatasi>().WithMessage("*en fazla 2 ondalık*");
        eksik.Should().Throw<IsKuraliHatasi>().WithMessage("A kitapçığında 2 soru puanı var*");
    }

    [Fact]
    public void Eksiksiz_anahtar_tamamlanabilir()
    {
        var g = CevapAnahtariKurali.YapiyiDenetle(Girdi(kitapciklar: [Kitapcik("A", "ABCDE"), Kitapcik("B", "EDCBA")]));

        CevapAnahtariKurali.TamamlanmaHatalari(g).Should().BeEmpty();
    }

    [Fact]
    public void Girilmemis_soru_tamamlanmayi_engeller()
    {
        var g = CevapAnahtariKurali.YapiyiDenetle(Girdi(kitapciklar: Kitapcik("A", "A-C-E")));

        CevapAnahtariKurali.TamamlanmaHatalari(g).Should().ContainSingle()
            .Which.Should().Be("A kitapçığında cevabı girilmemiş sorular var: 2, 4.");
    }

    [Fact]
    public void Coklu_dogru_kapaliyken_birden_fazla_sikli_soru_tamamlanmayi_engeller_aciksa_iptal_edilen_soru_gecerlidir()
    {
        var kapali = CevapAnahtariKurali.YapiyiDenetle(Girdi(coklu: false, kitapciklar: Kitapcik("A", "A[BC]CD[ABCDE]")));
        var acik = CevapAnahtariKurali.YapiyiDenetle(Girdi(coklu: true, kitapciklar: Kitapcik("A", "A[BC]CD[ABCDE]")));

        CevapAnahtariKurali.TamamlanmaHatalari(kapali).Should().ContainSingle().Which.Should().Contain("(2, 5)");
        CevapAnahtariKurali.TamamlanmaHatalari(acik).Should().BeEmpty();
    }

    [Fact]
    public void Elle_puanda_her_kitapcigin_toplami_maksimum_puana_esit_olmali()
    {
        var g = CevapAnahtariKurali.YapiyiDenetle(Girdi(dinamik: false, kitapciklar:
        [
            Kitapcik("A", "ABCDE", 10, 20, 30, 20, 20),
            Kitapcik("B", "ABCDE", 10, 20, 30, 20, 19.5m),
        ]));

        CevapAnahtariKurali.TamamlanmaHatalari(g).Should().ContainSingle()
            .Which.Should().Be("B kitapçığında soru puanlarının toplamı 99,5; maksimum puana (100) eşit olmalıdır.");
    }

    [Fact]
    public void Cok_sayida_eksik_soru_kisaltilarak_yazilir()
    {
        var g = CevapAnahtariKurali.YapiyiDenetle(Girdi(soru: 12, kitapciklar: Kitapcik("A", "------------")));

        CevapAnahtariKurali.TamamlanmaHatalari(g).Single().Should().EndWith("1, 2, 3, 4, 5, 6, 7, 8, 9, 10 … (toplam 12).");
    }
}
