using FluentAssertions;
using Sds.Domain.Notlandirma;

namespace Sds.UnitTests.Notlandirma;

/// <summary>
/// Elle hesaplanmış küçük dönem örneği (GEREKSINIMLER §10). Vize %40, Final %60, varsayılan şema
/// (AA 90, BA 85, BB 80, CB 70, CC 60, DC 50, FF 0), geçme 60, DC şartlı, GANO eşiği 2,50.
/// <code>
/// Öğr. | Vize | Final | Büt | Etkin          | 0,4·V + 0,6·E        | Yuvarlanmış | Harf | Durum
/// 1    | 50   | 70    | –   | 70 (final)     | 20 + 42   = 62       | 62          | CC   | Geçti
/// 2    | 40   | 30    | 75  | 75 (büt)       | 16 + 45   = 61       | 61          | CC   | Geçti
/// 3    | 80   | 55    | 40  | 55 (final)     | 32 + 33   = 65       | 65          | CC   | Geçti
/// 4    | 63   | 89    | –   | 89 (final)     | 25,2+53,4 = 78,6     | 79          | CB   | Geçti
/// 5    | 63   | 52    | –   | 52 (final)     | 25,2+31,2 = 56,4     | 56          | DC   | Şartlı (GANO 2,60 → Geçti, 2,40 → Kaldı)
/// 6    | 90   | –     | –   | – (0)          | 36 + 0    = 36       | 36          | FF   | Kaldı
/// 7    | 95   | 92    | –   | 92 (final)     | 38 + 55,2 = 93,2     | 93          | AA   | Geçti
/// 8    | –    | –     | –   | – (0)          | 0                    | 0           | FF   | Kaldı, "Sınavlara girmedi"
/// </code>
/// Sınıf: Toplam 8, Giren 7 (8. öğrenci hiçbir sınava girmedi), Geçti 5, Şartlı 1, Kaldı 1 (+1 girmedi).
/// Başarı oranı = Geçti / Giren = 5 / 7 = %71,43. Ağırlıklı ortalama (girenler) = (62+61+65+79+56+36+93) / 7 = 452 / 7 = 64,57.
/// </summary>
public class DonemNotuElleHesapTestleri
{
    private static readonly NotlandirmaYonetmeligi Y = NotlandirmaYonetmeligi.Varsayilan;

    public static TheoryData<int, decimal?, decimal?, decimal?, decimal?, EtkinSinav, decimal, string, DonemDurumu> Ornek => new()
    {
        { 1, 50, 70, null, 70, EtkinSinav.Final, 62, "CC", DonemDurumu.Gecti },
        { 2, 40, 30, 75, 75, EtkinSinav.Butunleme, 61, "CC", DonemDurumu.Gecti },
        { 3, 80, 55, 40, 55, EtkinSinav.Final, 65, "CC", DonemDurumu.Gecti },
        { 4, 63, 89, null, 89, EtkinSinav.Final, 79, "CB", DonemDurumu.Gecti },
        { 5, 63, 52, null, 52, EtkinSinav.Final, 56, "DC", DonemDurumu.Sartli },
        { 6, 90, null, null, null, EtkinSinav.Yok, 36, "FF", DonemDurumu.Kaldi },
        { 7, 95, 92, null, 92, EtkinSinav.Final, 93, "AA", DonemDurumu.Gecti },
        { 8, null, null, null, null, EtkinSinav.Yok, 0, "FF", DonemDurumu.Kaldi },
    };

    [Theory]
    [MemberData(nameof(Ornek))]
    public void Ornekteki_her_ogrenci_elle_hesapla_ayni_cikar(
        int ogrenci, decimal? vize, decimal? final, decimal? but, decimal? etkin, EtkinSinav kaynak, decimal agirlikli, string harf, DonemDurumu durum)
    {
        var n = DonemNotuKurali.Hesapla(Y, new DonemPuanlari(vize, final, but), gano: null);

        n.Etkin.Should().Be(etkin, $"{ogrenci}. öğrencinin etkin sınavı");
        n.EtkinSinav.Should().Be(kaynak);
        n.Agirlikli.Should().Be(agirlikli);
        n.Harf.Should().Be(harf);
        n.Durum.Should().Be(durum);
        n.SinavlaraGirmedi.Should().Be(ogrenci == 8);
    }

    [Theory]
    [InlineData(2.60, DonemDurumu.Gecti)]
    [InlineData(2.50, DonemDurumu.Gecti)]
    [InlineData(2.49, DonemDurumu.Kaldi)]
    [InlineData(2.40, DonemDurumu.Kaldi)]
    public void DC_alan_ogrenci_GANO_girilince_gecer_ya_da_kalir(decimal gano, DonemDurumu beklenen)
    {
        var n = DonemNotuKurali.Hesapla(Y, new DonemPuanlari(63, 52, null), gano);

        n.Harf.Should().Be("DC");
        n.Durum.Should().Be(beklenen);
        n.GanoIleKarar.Should().BeTrue();
    }

    [Fact]
    public void DC_olmayan_ogrencide_GANO_durumu_degistirmez()
    {
        var gecen = DonemNotuKurali.Hesapla(Y, new DonemPuanlari(50, 70, null), gano: 1.20m);
        var kalan = DonemNotuKurali.Hesapla(Y, new DonemPuanlari(90, null, null), gano: 3.90m);

        gecen.Durum.Should().Be(DonemDurumu.Gecti);
        kalan.Durum.Should().Be(DonemDurumu.Kaldi);
        gecen.GanoIleKarar.Should().BeFalse();
    }

    [Fact]
    public void Sinif_ozeti_elle_hesapla_ayni_cikar()
    {
        var notlar = Ornek.Select(r => DonemNotuKurali.Hesapla(Y, new DonemPuanlari((decimal?)r[1], (decimal?)r[2], (decimal?)r[3]), null)).ToList();

        var ozet = DonemNotuKurali.Ozet(notlar);

        ozet.Toplam.Should().Be(8);
        ozet.Giren.Should().Be(7);
        ozet.Gecti.Should().Be(5);
        ozet.Sartli.Should().Be(1);
        ozet.Kaldi.Should().Be(1);
        ozet.SinavlaraGirmedi.Should().Be(1);
        ozet.BasariOrani.Should().BeApproximately(71.43m, 0.01m);
        ozet.Agirlikli.Ortalama.Should().BeApproximately(64.57m, 0.01m);
        ozet.Agirlikli.Giren.Should().Be(7);
        ozet.Agirlikli.EnDusuk.Should().Be(36);
        ozet.Agirlikli.EnYuksek.Should().Be(93);
        ozet.Agirlikli.Medyan.Should().Be(62);
    }

    [Fact]
    public void Harf_dagilimi_semadaki_sirayla_ve_yalniz_girenlerle()
    {
        var notlar = Ornek.Select(r => DonemNotuKurali.Hesapla(Y, new DonemPuanlari((decimal?)r[1], (decimal?)r[2], (decimal?)r[3]), null)).ToList();

        var dagilim = HarfNotuKurali.Dagilim(Y.HarfSemasi, notlar.Where(n => !n.SinavlaraGirmedi).Select(n => n.Harf));

        dagilim.Select(d => (d.Harf, d.Sayi)).Should().Equal(
            ("AA", 1), ("BA", 0), ("BB", 0), ("CB", 1), ("CC", 3), ("DC", 1), ("FF", 1));
    }

    [Fact]
    public void Butunleme_finale_esitse_final_etkin_sayilir()
    {
        var n = DonemNotuKurali.Hesapla(Y, new DonemPuanlari(50, 60, 60), null);

        n.EtkinSinav.Should().Be(EtkinSinav.Final);
        n.Etkin.Should().Be(60);
    }

    [Fact]
    public void Finale_girmeyip_butunlemeye_giren_icin_butunleme_etkindir()
    {
        var n = DonemNotuKurali.Hesapla(Y, new DonemPuanlari(70, null, 80), null);

        n.EtkinSinav.Should().Be(EtkinSinav.Butunleme);
        n.Agirlikli.Should().Be(76); // 28 + 48
        n.Harf.Should().Be("CB");
    }

    [Fact]
    public void Yalniz_vize_ve_butunleme_girilmis_derste_butunleme_finalin_yerine_gecer()
    {
        var n = DonemNotuKurali.Hesapla(Y, new DonemPuanlari(60, null, 65), null);

        n.Agirlikli.Should().Be(63); // 24 + 39
        n.Durum.Should().Be(DonemDurumu.Gecti);
    }

    [Fact]
    public void Agirliklar_snapshottan_okunur()
    {
        var y = Y with { VizeAgirligi = 30, FinalAgirligi = 70 };

        DonemNotuKurali.Hesapla(y, new DonemPuanlari(50, 70, null), null).Agirlikli.Should().Be(64); // 15 + 49
    }

    [Theory]
    [InlineData(100, "AA")]
    [InlineData(90, "AA")]
    [InlineData(89, "BA")]
    [InlineData(85, "BA")]
    [InlineData(84, "BB")]
    [InlineData(80, "BB")]
    [InlineData(79, "CB")]
    [InlineData(70, "CB")]
    [InlineData(69, "CC")]
    [InlineData(60, "CC")]
    [InlineData(59, "DC")]
    [InlineData(50, "DC")]
    [InlineData(49, "FF")]
    [InlineData(0, "FF")]
    public void Varsayilan_semada_sinirlar(decimal puan, string harf)
    {
        HarfNotuKurali.Harf(HarfNotuSemasi.Varsayilan, puan, 100).Should().Be(harf);
    }

    [Theory]
    [InlineData(59, DonemDurumu.Sartli)]
    [InlineData(60, DonemDurumu.Gecti)]
    [InlineData(49, DonemDurumu.Kaldi)]
    public void Gecme_siniri(decimal agirlikli, DonemDurumu durum)
    {
        var harf = HarfNotuKurali.Harf(Y.HarfSemasi, agirlikli, 100);

        DonemNotuKurali.Durum(Y, agirlikli, harf, gano: null).Should().Be(durum);
    }

    [Fact]
    public void Maks_puani_100_olmayan_sinav_100_uzerinden_olceklenir()
    {
        HarfNotuKurali.YuzlukPuan(45, 50).Should().Be(90);
        HarfNotuKurali.YuzlukPuan(33, 40).Should().Be(83); // 82,5 → 83
        HarfNotuKurali.Harf(HarfNotuSemasi.Varsayilan, 45, 50).Should().Be("AA");
    }
}
