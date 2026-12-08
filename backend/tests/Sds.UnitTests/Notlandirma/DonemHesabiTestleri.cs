using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Notlandirma;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Notlandirma;

/// <summary>Dönem değerlendirmesinin sınavlardan hesaplanması (GEREKSINIMLER §9.4, §10, §7.6 dönem düzeyi).</summary>
public class DonemHesabiTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Hoca = Guid.NewGuid();
    private static readonly Guid Ders = Guid.NewGuid();
    private static readonly Guid Oc1 = Guid.NewGuid();
    private static readonly DonemKurallari Kurallar = new(NotlandirmaYonetmeligi.Varsayilan, 50);

    /// <summary>
    /// Tek sorulu (100 puan) tamamlanmış açık uçlu sınav; çıktı bu soruya bağlı olduğu için öğrenci çıktı başarısı = puanı.
    /// Puanı boş olan öğrenci listede var ama sınava girmedi.
    /// </summary>
    private static Sinav Sinav(SinavTuru tur, decimal maks, params (string No, decimal? Puan)[] ogrenciler)
    {
        var s = new Sinav(Ders, tur, SinavFormati.AcikUclu, Hoca, Zaman);
        s.SinifListesiEkle(
            new SinavDosyasi(s.Id, DosyaTuru.SinifListesi, 1, "liste.xlsx", 3, Hoca, Zaman, [], []),
            ogrenciler.Select((o, i) => new SinavListeOgrencisi(s.Id, 1, i + 2, o.No, $"ÖĞRENCİ {o.No}")),
            Zaman);
        s.SoruYapisiniKaydet(1, maks, true, null, Zaman);
        s.PuanlariYaz(
            ogrenciler.Where(o => o.Puan is not null).Select(o => new PuanGirdisi(o.No, new AcikUcluPuan([o.Puan], null), null)).ToList(),
            PuanKaynagi.PuanDosyasi,
            Hoca,
            Zaman);
        s.PuanlariTamamla(Zaman);
        s.NotDuzenlemeyiTamamla(Zaman);
        s.CiktilariKaydet([new SinavCiktisiGirdisi(Oc1, $"{tur} metni", [1])], Zaman);
        s.Tamamla(AnalizKurallari.Varsayilan, HarfNotuSemasi.Varsayilan, Zaman.AddDays((int)tur));
        return s;
    }

    private static Sinav Sinav(SinavTuru tur, params (string No, decimal? Puan)[] ogrenciler) => Sinav(tur, 100, ogrenciler);

    [Fact]
    public void Listeler_birlesir_eksik_liste_ve_sinavlara_girmeyen_ayrilir()
    {
        var vize = Sinav(SinavTuru.Vize, ("1001", 50), ("1002", 40), ("1003", 90), ("1004", null));
        var final = Sinav(SinavTuru.Final, ("1001", 70), ("1002", 30), ("1003", null), ("1004", null), ("1005", 70));
        var but = Sinav(SinavTuru.Butunleme, ("1002", 75));

        var r = DonemHesabi.Hesapla(Kurallar, [vize, final, but], new Dictionary<string, decimal>());

        r.Ogrenciler.Select(o => o.OgrenciNo).Should().Equal("1001", "1002", "1003", "1004", "1005");
        var o1 = r.Ogrenciler[0];
        o1.Not.Agirlikli.Should().Be(62);
        o1.Not.Harf.Should().Be("CC");
        o1.EksikListeler.Should().BeEmpty("bütünleme listesinde olmaması normaldir");

        var o2 = r.Ogrenciler[1];
        o2.Butunleme.Should().Be(75);
        o2.Not.EtkinSinav.Should().Be(EtkinSinav.Butunleme);
        o2.Not.Agirlikli.Should().Be(61);

        var o3 = r.Ogrenciler[2];
        o3.Final.Should().BeNull("finale girmedi");
        o3.Not.Agirlikli.Should().Be(36);
        o3.Not.Durum.Should().Be(DonemDurumu.Kaldi);
        o3.Not.SinavlaraGirmedi.Should().BeFalse();

        r.Ogrenciler[3].Not.SinavlaraGirmedi.Should().BeTrue();
        r.Ogrenciler[3].Not.Harf.Should().Be("FF");

        var o5 = r.Ogrenciler[4];
        o5.EksikListeler.Should().Equal(SinavTuru.Vize);
        o5.Not.Agirlikli.Should().Be(42);

        r.Ozet.Toplam.Should().Be(5);
        r.Ozet.Giren.Should().Be(4);
        r.Ozet.SinavlaraGirmedi.Should().Be(1);
        r.Ozet.Gecti.Should().Be(2);
        r.Ozet.Kaldi.Should().Be(2);
        r.Ozet.BasariOrani.Should().Be(50);
        r.HarfDagilimi.Sum(h => h.Sayi).Should().Be(4, "hiçbir sınava girmeyen harf dağılımına katılmaz");
        r.HarfDagilimi.Single(h => h.Harf == "CC").Sayi.Should().Be(2);
        r.HarfDagilimi.Single(h => h.Harf == "FF").Sayi.Should().Be(2);
        r.AgirlikliDagilim.Sum().Should().Be(4);
        r.AgirlikliDagilim[6].Should().Be(2, "61 ve 62 60–70 aralığında");

        r.Sinavlar.Select(s => s.Tur).Should().Equal(SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme);
        r.Sinavlar[1].Ozet.Giren.Should().Be(3);
        r.Sinavlar[1].BasariOrani.Should().BeApproximately(66.67m, 0.01m);
    }

    [Fact]
    public void Final_yoksa_butunleme_ana_liste_sayilir()
    {
        var vize = Sinav(SinavTuru.Vize, ("1001", 60), ("1002", 50));
        var but = Sinav(SinavTuru.Butunleme, ("1001", 65));

        var r = DonemHesabi.Hesapla(Kurallar, [vize, but], new Dictionary<string, decimal>());

        r.Ogrenciler[0].Not.Agirlikli.Should().Be(63);
        r.Ogrenciler[1].EksikListeler.Should().Equal(SinavTuru.Butunleme);
    }

    [Fact]
    public void GANO_DC_ogrencisinin_durumunu_belirler()
    {
        var vize = Sinav(SinavTuru.Vize, ("1001", 63), ("1002", 63), ("1003", 63));
        var final = Sinav(SinavTuru.Final, ("1001", 52), ("1002", 52), ("1003", 52));

        var r = DonemHesabi.Hesapla(Kurallar, [vize, final], new Dictionary<string, decimal> { ["1001"] = 2.60m, ["1002"] = 2.40m });

        r.Ogrenciler.Select(o => o.Not.Harf).Should().AllBe("DC");
        r.Ogrenciler.Select(o => o.Not.Durum).Should().Equal(DonemDurumu.Gecti, DonemDurumu.Kaldi, DonemDurumu.Sartli);
        r.Ogrenciler[0].Gano.Should().Be(2.60m);
        r.Ozet.Gecti.Should().Be(1);
        r.Ozet.Sartli.Should().Be(1);
        r.Ozet.Kaldi.Should().Be(1);
    }

    [Fact]
    public void Maks_puani_100_olmayan_sinav_olceklenir()
    {
        var vize = Sinav(SinavTuru.Vize, 50, ("1001", 25));
        var final = Sinav(SinavTuru.Final, ("1001", 70));

        var r = DonemHesabi.Hesapla(Kurallar, [vize, final], new Dictionary<string, decimal>());

        r.Ogrenciler[0].Vize.Should().Be(50);
        r.Ogrenciler[0].Not.Agirlikli.Should().Be(62);
    }

    /// <summary>
    /// Elle hesaplanmış dönem çıktı örneği (ÖÇ1 üç sınavda da aynı kimlikle, öğrenci çıktı başarısı = puanı):
    /// <code>
    /// Öğr. | Vize | Final | Büt | Etkin | Dönem ÖÇ1
    /// 1001 | 50   | 80    | –   | final | 0,4·50 + 0,6·80 = 68
    /// 1002 | 100  | –     | –   | yok   | yalnız vize (ağırlık yeniden dağıtılır) = 100
    /// 1003 | 40   | 20    | 90  | büt   | 0,4·40 + 0,6·90 = 70
    /// Sınıf: (68 + 100 + 70) / 3 = 79,33; ulaşan (≥ 50) 3/3.
    /// </code>
    /// </summary>
    [Fact]
    public void Cikti_kimlige_gore_vize_ve_etkin_sinav_agirliklariyla_birlesir()
    {
        var vize = Sinav(SinavTuru.Vize, ("1001", 50), ("1002", 100), ("1003", 40));
        var final = Sinav(SinavTuru.Final, ("1001", 80), ("1002", null), ("1003", 20));
        var but = Sinav(SinavTuru.Butunleme, ("1003", 90));

        var r = DonemHesabi.Hesapla(Kurallar, [vize, final, but], new Dictionary<string, decimal>());

        var c = r.Ciktilar.Should().ContainSingle().Subject;
        c.OgrenmeCiktisiId.Should().Be(Oc1);
        c.Aciklama.Should().Be("Butunleme metni", "metin en son tamamlanan sınavdaki snapshot'tan");
        c.Sinavlar[SinavTuru.Vize].Ortalama.Should().BeApproximately(190m / 3, 0.0001m);
        c.Sinavlar[SinavTuru.Final].Ortalama.Should().Be(50);
        c.Sinavlar[SinavTuru.Butunleme].Ortalama.Should().Be(90);
        c.Donem.Ortalama.Should().BeApproximately(238m / 3, 0.0001m);
        c.Donem.OgrenciSayisi.Should().Be(3);
        c.Donem.UlasanSayisi.Should().Be(3);
    }

    [Fact]
    public void Taslak_sinav_hesaba_verilemez()
    {
        var taslak = new Sinav(Ders, SinavTuru.Vize, SinavFormati.AcikUclu, Hoca, Zaman);

        var islem = () => DonemHesabi.Hesapla(Kurallar, [taslak], new Dictionary<string, decimal>());

        islem.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Dönem_kaydi_kurallari_snapshot_olarak_tutar_GANO_yazar_ve_siler()
    {
        var d = new DonemDegerlendirmesi(Ders, Kurallar, Hoca, Zaman);

        d.GanoYaz([("1001", 2.555m), ("1002", 3)], Hoca, Zaman);
        d.GanoYaz([("1002", null), ("1001", 2.4m)], Hoca, Zaman);

        d.GanoTablosu().Should().BeEquivalentTo(new Dictionary<string, decimal> { ["1001"] = 2.4m });
        var hatali = () => d.GanoYaz([("1003", 4.5m)], Hoca, Zaman);
        hatali.Should().Throw<IsKuraliHatasi>().WithMessage("*0 ile 4*");

        var yeni = new DonemKurallari(NotlandirmaYonetmeligi.Varsayilan with { VizeAgirligi = 30, FinalAgirligi = 70 }, 50);
        d.Kurallar.AyniMi(yeni).Should().BeFalse();
        d.KurallariGuncelle(yeni, Hoca, Zaman.AddDays(1));
        d.Kurallar.Should().Be(yeni);
        d.KuralTarihi.Should().Be(Zaman.AddDays(1));

        var gecersiz = () => d.KurallariGuncelle(new DonemKurallari(NotlandirmaYonetmeligi.Varsayilan with { VizeAgirligi = 10 }, 50), Hoca, Zaman);
        gecersiz.Should().Throw<IsKuraliHatasi>().WithMessage("*%100*");
    }
}
