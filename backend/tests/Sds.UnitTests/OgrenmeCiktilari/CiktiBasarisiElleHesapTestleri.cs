using FluentAssertions;
using Sds.Domain.Notlandirma;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Optik;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.OgrenmeCiktilari;

/// <summary>
/// Kabul ölçütü 8 (GEREKSINIMLER §16): öğrenme çıktısı başarıları elle hesaplanmış küçük bir örnekle birebir aynı çıkmalı.
/// <para>
/// A kitapçığı: anahtar <c>ABCDE</c>, puanlar 10, 20, 20, 25, 25 (dinamik puan kapalı, toplam 100).
/// B kitapçığı → A eşlemesi: B1→A3, B2→A1, B3→A5, B4→A2, B5→A4; B anahtarı <c>CAEBD</c>, puanlar 20, 10, 25, 20, 25.
/// ÖÇ1 = {A1, A2, A3} (50 puan), ÖÇ2 = {A3, A4, A5} (70 puan); A3 iki çıktıya da bağlı.
/// </para>
/// <code>
/// Öğrenci  Kit.  Cevap   Doğru (A no.)                 ÖÇ1              ÖÇ2                      Ham
/// Ö1       A     ABC--   A1 A2 A3                      50/50 = %100     20/70 = %28,5714         50
/// Ö2       B     CBEB-   B1→A3, B3→A5, B4→A2           (20+20)/50 = %80 (20+25)/70 = %64,2857    65
///                        (B2 = B yanlış, doğrusu A; B5 boş)
/// Ö3       A     ---DE   A4 A5                         0/50 = %0        50/70 = %71,4286         50
///
/// Sınıf ÖÇ1: (100 + 80 + 0) / 3 = %60;              ulaşan (≥ %50): Ö1, Ö2 → 2/3 = %66,67
/// Sınıf ÖÇ2: (28,5714 + 64,2857 + 71,4286) / 3 = 11500/70/3 = %54,7619; ulaşan: Ö2, Ö3 → 2/3 = %66,67
/// </code>
/// Eşleme yapılmasaydı (Ö2'nin cevapları A sırasında okunsaydı) Ö2'nin sonuçları farklı çıkardı.
/// </summary>
public class CiktiBasarisiElleHesapTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Hoca = Guid.NewGuid();
    private static readonly Guid Oc1 = Guid.NewGuid();
    private static readonly Guid Oc2 = Guid.NewGuid();
    private readonly Sinav _s = new(Guid.NewGuid(), SinavTuru.Vize, SinavFormati.CoktanSecmeli, Hoca, Zaman);

    private const string O1 = "233301001";
    private const string O2 = "233301002";
    private const string O3 = "233301003";
    private const string Girmeyen = "233301004";
    private const string Elle = "233301005";

    private SinavDosyasi Dosya(DosyaTuru tur, int sira = 1) =>
        new(_s.Id, tur, sira, tur == DosyaTuru.Optik ? "optik.txt" : "liste.xlsx", 3, Hoca, Zaman, [], []);

    private void Hazirla(bool ekOgrenciler = false)
    {
        _s.OptikYukle(
            Dosya(DosyaTuru.Optik),
            OptikFormatAyari.Varsayilan,
            5,
            [
                new SinavOptikKaydi(_s.Id, 1, O1, false, "Ö1", "A", "1", "ABC--"),
                new SinavOptikKaydi(_s.Id, 2, O2, false, "Ö2", "B", "1", "CBEB-"),
                new SinavOptikKaydi(_s.Id, 3, O3, false, "Ö3", "A", "1", "---DE"),
            ],
            Zaman);
        var liste = ekOgrenciler ? new[] { O1, O2, O3, Girmeyen, Elle } : [O1, O2, O3];
        _s.SinifListesiEkle(Dosya(DosyaTuru.SinifListesi), liste.Select((n, i) => new SinavListeOgrencisi(_s.Id, 1, i + 2, n, "Ad " + n)), Zaman);
        _s.CevapAnahtariniKaydet(
            new CevapAnahtariGirdisi(100, 5, 2, false, false, [
                new KitapcikGirdisi("A", null, ["A", "B", "C", "D", "E"], [10, 20, 20, 25, 25]),
                new KitapcikGirdisi("B", null, ["C", "A", "E", "B", "D"], [20, 10, 25, 20, 25]),
            ]),
            Zaman);
        _s.CevapAnahtariniTamamla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);
        if (ekOgrenciler)
        {
            // Optik kağıdı kaybolan öğrenciye elle puan: sınava girmiş sayılır ama optik cevabı olmadığı için çıktı analizine katılmaz.
            _s.ElleDuzelt(Elle, PuanAlani.HamPuan, 90, "Optik kağıdı okunamadı", Hoca, Zaman);
        }

        _s.NotDuzenlemeyiTamamla(Zaman);
        _s.KitapcikEslemesiniKaydet(new Dictionary<string, IReadOnlyList<int>> { ["B"] = [3, 1, 5, 2, 4] }, Zaman);
        _s.CiktilariKaydet(
            [
                new SinavCiktisiGirdisi(Oc1, "Temel kavramları açıklar", [1, 2, 3]),
                new SinavCiktisiGirdisi(Oc2, "Problem çözer", [3, 4, 5]),
            ],
            Zaman);
        _s.Tamamla(AnalizKurallari.Varsayilan, HarfNotuSemasi.Varsayilan, Zaman);
    }

    private SinavAnalizi Analiz() => _s.Analiz(_s.AnalizKurallari!);

    private static decimal? Basari(SinavAnalizi a, string no, int sira) =>
        a.Ogrenciler.Single(o => o.Satir.Ogrenci.OgrenciNo == no).CiktiBasarilari[a.Ciktilar[sira - 1].Cikti.Id];

    [Fact]
    public void Ham_puanlar_kitapcik_anahtariyla_dogru()
    {
        Hazirla();

        var tablo = _s.NotTablosu().ToDictionary(s => s.Ogrenci.OgrenciNo, s => s.HamPuan);
        tablo.Should().BeEquivalentTo(new Dictionary<string, decimal> { [O1] = 50, [O2] = 65, [O3] = 50 });
    }

    [Fact]
    public void Ogrenci_cikti_basarilari_elle_hesapla_birebir_ayni()
    {
        Hazirla();
        var a = Analiz();

        Basari(a, O1, 1).Should().Be(100);
        Basari(a, O2, 1).Should().Be(80);
        Basari(a, O3, 1).Should().Be(0);
        Basari(a, O1, 2)!.Value.Should().BeApproximately(28.5714m, 0.0001m);
        Basari(a, O2, 2)!.Value.Should().BeApproximately(64.2857m, 0.0001m);
        Basari(a, O3, 2)!.Value.Should().BeApproximately(71.4286m, 0.0001m);
    }

    [Fact]
    public void Sinif_cikti_basarisi_ve_ulasan_orani_elle_hesapla_birebir_ayni()
    {
        Hazirla();
        var a = Analiz();

        var oc1 = a.Ciktilar[0];
        oc1.Cikti.OgrenmeCiktisiId.Should().Be(Oc1);
        oc1.ToplamPuan.Should().Be(50);
        oc1.Basari.Ortalama.Should().Be(60);
        Math.Round(oc1.Basari.UlasanOrani!.Value, 2).Should().Be(66.67m);
        oc1.Basari.UlasanSayisi.Should().Be(2);
        oc1.Basari.OgrenciSayisi.Should().Be(3);

        var oc2 = a.Ciktilar[1];
        oc2.ToplamPuan.Should().Be(70);
        Math.Round(oc2.Basari.Ortalama!.Value, 3).Should().Be(54.762m);
        oc2.Basari.Ortalama!.Value.Should().BeApproximately(11500m / 70 / 3, 0.000001m);
        Math.Round(oc2.Basari.UlasanOrani!.Value, 2).Should().Be(66.67m);
        oc2.Basari.UlasanSayisi.Should().Be(2);
    }

    [Fact]
    public void B_kitapcigi_cevaplari_A_numarasina_cevrilir()
    {
        Hazirla();
        var o2 = Analiz().Ogrenciler.Single(o => o.Satir.Ogrenci.OgrenciNo == O2).Cevaplar!;

        o2.Select(c => (c.SoruNo, c.KitapcikSoruNo, c.Verilen, c.Dogru)).Should().Equal(
            (1, 2, 'B', false),
            (2, 4, 'B', true),
            (3, 1, 'C', true),
            (4, 5, '-', false),
            (5, 3, 'E', true));
        o2.Sum(c => c.Alinan).Should().Be(65);
    }

    [Fact]
    public void Soru_bazli_dogru_oranlari_A_numarasina_gore()
    {
        Hazirla();
        var sorular = Analiz().Sorular;

        sorular.Select(s => s.DogruSayisi).Should().Equal(1, 2, 2, 1, 2);
        sorular.Select(s => s.Puan).Should().Equal(10, 20, 20, 25, 25);
        sorular.Should().OnlyContain(s => s.OgrenciSayisi == 3);

        // A1'in B'deki karşılığı B2 (doğrusu A); Ö2 B işaretledi.
        var b = sorular[0].Siklar.Single(k => k.Kitapcik == "B");
        b.KitapcikSoruNo.Should().Be(2);
        b.DogruSiklar.Should().Be("A");
        b.Sayilar['B'].Should().Be(1);
        sorular[0].Siklar.Single(k => k.Kitapcik == "A").Sayilar[CevapKurali.Bos].Should().Be(1);
    }

    [Fact]
    public void Kartlar_basari_orani_ve_dagilim()
    {
        Hazirla();
        var a = Analiz();

        a.Ozet.Giren.Should().Be(3);
        a.Ozet.Ortalama.Should().Be(55);
        a.BasariliSayisi.Should().Be(1);
        Math.Round(a.BasariOrani!.Value, 2).Should().Be(33.33m);
        a.PuanDagilimi.Should().Equal(0, 0, 0, 0, 0, 2, 1, 0, 0, 0);
    }

    [Fact]
    public void Girmeyen_ve_optik_cevabi_olmayan_ogrenci_cikti_analizini_degistirmez()
    {
        Hazirla(ekOgrenciler: true);
        var a = Analiz();

        a.Ciktilar[0].Basari.Ortalama.Should().Be(60);
        Math.Round(a.Ciktilar[1].Basari.Ortalama!.Value, 3).Should().Be(54.762m);
        a.Ciktilar[0].Basari.OgrenciSayisi.Should().Be(3);
        a.SoruAnaliziOgrenciSayisi.Should().Be(3);
        a.OptiksizGirenSayisi.Should().Be(1);

        // Kartlar ve başarı oranı elle puan girilen öğrenciyi de sayar; girmeyen yalnız toplamda.
        a.Ozet.Toplam.Should().Be(5);
        a.Ozet.Giren.Should().Be(4);
        a.BasariliSayisi.Should().Be(2);
        a.Ogrenciler.Single(o => o.Satir.Ogrenci.OgrenciNo == Elle).CiktiBasarilari.Values.Should().OnlyContain(v => v == null);
    }

    [Fact]
    public void Analiz_snapshot_esiklerini_kullanir()
    {
        Hazirla();

        var a = _s.Analiz(new AnalizKurallari(50, 80));

        a.BasariliSayisi.Should().Be(3);
        a.Ciktilar[0].Basari.UlasanSayisi.Should().Be(2);
        a.Ciktilar[1].Basari.UlasanSayisi.Should().Be(0);
        _s.AnalizKurallari.Should().Be(AnalizKurallari.Varsayilan);
    }
}
