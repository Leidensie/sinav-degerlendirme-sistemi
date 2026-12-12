using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Raporlama;

namespace Sds.UnitTests.Raporlama;

/// <summary>
/// İyi / orta / kötü kağıt seçimi (GEREKSINIMLER-v2 §6): her gruptan n öğrenci (varsayılan 1, en fazla 10). İyi = en yüksek n,
/// Kötü = en düşük n, Orta = ortalamaya en yakın n; eşitlikte küçük öğrenci numarası. Elle hesaplanmış örnek.
/// </summary>
public class KagitSecimiTestleri
{
    // Puanlar: 001:92 002:40 003:61 004:10 005:75 006:61 007:58 008:92 → ortalama 489/8 = 61,125
    private static readonly FormOgrencisi[] Ogrenciler =
    [
        new("005", "E", 75, 75, [75]),
        new("001", "A", 92, 92, [92]),
        new("003", "C", 61, 61, [61]),
        new("008", "H", 92, 92, [92]),
        new("002", "B", 40, 40, [40]),
        new("004", "D", 10, 10, [10]),
        new("007", "G", 58, 58, [58]),
        new("006", "F", 61, 61, [61]),
    ];

    private static SinavFormuHesabi Hesap(int n) => SinavFormuKurali.Hesapla(Ogrenciler, [100], 100, [61m], kagitSayisi: n);

    [Fact]
    public void Varsayilan_her_gruptan_bir_kagit()
    {
        var h = SinavFormuKurali.Hesapla(Ogrenciler, [100], 100, [61m]);

        h.IyiKagitlar.Select(k => k.OgrenciNo).Should().Equal("001");
        h.OrtaKagitlar.Select(k => k.OgrenciNo).Should().Equal("003");
        h.KotuKagitlar.Select(k => k.OgrenciNo).Should().Equal("004");
        h.Iyi!.OgrenciNo.Should().Be("001");
    }

    [Fact]
    public void Uc_kagit_elle_secimle_ayni()
    {
        var h = Hesap(3);

        // İyi: 92 (001), 92 (008), 75 (005) – eşit 92'lerde küçük numara önce.
        h.IyiKagitlar.Select(k => k.OgrenciNo).Should().Equal("001", "008", "005");
        // Kötü: 10 (004), 40 (002), 58 (007).
        h.KotuKagitlar.Select(k => k.OgrenciNo).Should().Equal("004", "002", "007");
        // Orta: |61−61,125| = 0,125 (003, 006), |58−61,125| = 3,125 (007).
        h.OrtaKagitlar.Select(k => k.OgrenciNo).Should().Equal("003", "006", "007");
        h.KagitSayisi.Should().Be(3);
    }

    [Fact]
    public void Ogrenci_sayisi_n_den_azsa_hepsi_alinir()
    {
        var h = Hesap(10);

        h.IyiKagitlar.Should().HaveCount(8);
        h.IyiKagitlar.Select(k => k.Puan).Should().BeInDescendingOrder();
        h.KotuKagitlar.Select(k => k.Puan).Should().BeInAscendingOrder();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Kagit_sayisi_bir_ile_on_arasinda(int n)
    {
        var hesap = () => Hesap(n);
        hesap.Should().Throw<IsKuraliHatasi>().WithMessage("*1 ile 10*");
    }

    [Fact]
    public void Coktan_secmelide_cevaplar_kagida_tasinir()
    {
        KagitCevabi[] cevaplar = [new("A", "A", CevapDurumu.Dogru), new("C", "B", CevapDurumu.Yanlis), new("", "D", CevapDurumu.Bos)];
        FormOgrencisi[] ogrenciler = [new("1", "A", 10, 10, [5, 0, 0], cevaplar)];

        var h = SinavFormuKurali.Hesapla(ogrenciler, [5, 5, 5], 15, [100m, 0m, 0m]);

        h.Iyi!.Cevaplar.Should().Equal(cevaplar);
    }

    [Theory]
    [InlineData("A", "A", CevapDurumu.Dogru)]
    [InlineData("B", "A", CevapDurumu.Yanlis)]
    [InlineData("", "A", CevapDurumu.Bos)]
    [InlineData(" ", "A", CevapDurumu.Bos)]
    [InlineData("-", "A", CevapDurumu.Bos)]
    public void Cevap_durumu(string verilen, string dogru, CevapDurumu beklenen) =>
        KagitCevabi.Olustur(verilen, dogru, beklenen == CevapDurumu.Dogru).Durum.Should().Be(beklenen);
}
