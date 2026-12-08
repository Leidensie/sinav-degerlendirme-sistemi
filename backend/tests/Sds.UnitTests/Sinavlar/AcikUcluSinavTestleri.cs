using FluentAssertions;
using Sds.Domain.Notlandirma;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Optik;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

/// <summary>Açık uçlu sınav sihirbazı (GEREKSINIMLER §8) ve analizi (§9.2, §7.6 son kısım).</summary>
public class AcikUcluSinavTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Hoca = Guid.NewGuid();
    private readonly Sinav _s = new(Guid.NewGuid(), SinavTuru.Final, SinavFormati.AcikUclu, Hoca, Zaman);

    private SinavDosyasi Dosya(DosyaTuru tur, int sira = 1) => new(_s.Id, tur, sira, "liste.xlsx", 3, Hoca, Zaman, [], []);

    private void ListeYukle(params string[] numaralar) =>
        _s.SinifListesiEkle(
            Dosya(DosyaTuru.SinifListesi, _s.SiradakiListeNo),
            numaralar.Select((no, i) => new SinavListeOgrencisi(_s.Id, _s.SiradakiListeNo, i + 2, no, $"ÖĞRENCİ {no}")),
            Zaman);

    private static PuanGirdisi Soru(string no, int? satir, params decimal?[] sorular) => new(no, new AcikUcluPuan(sorular, null), satir);

    private static PuanGirdisi Toplam(string no, decimal? notu, int? satir = null) => new(no, new AcikUcluPuan(null, notu), satir);

    private void Yaz(params PuanGirdisi[] girdiler) => _s.PuanlariYaz(girdiler, PuanKaynagi.PuanDosyasi, Hoca, Zaman);

    private SinavOgrencisi Ogrenci(string no) => _s.Ogrenciler.Single(o => o.OgrenciNo == no);

    [Fact]
    public void Optik_ve_cevap_anahtari_islemleri_acik_uclu_sinavda_yapilamaz_tersi_de()
    {
        var optik = () => _s.OptikYukle(Dosya(DosyaTuru.Optik), OptikFormatAyari.Varsayilan, 5, [], Zaman);
        optik.Should().Throw<IsKuraliHatasi>().WithMessage("*açık uçlu sınavda yapılamaz*");

        var coktan = new Sinav(Guid.NewGuid(), SinavTuru.Vize, SinavFormati.CoktanSecmeli, Hoca, Zaman);
        var yapi = () => coktan.SoruYapisiniKaydet(10, 100, true, null, Zaman);
        yapi.Should().Throw<IsKuraliHatasi>().WithMessage("*yalnızca açık uçlu*");
    }

    [Fact]
    public void Adimlar_sirayla_tamamlanir_ham_puan_yuvarlanir_puani_olmayan_girmedi_olur()
    {
        ListeYukle("1001", "1002", "1003", "1004");
        _s.TamamlananAdim.Should().Be(1, "açık uçluda 1. adım yalnız sınıf listesidir");

        _s.SoruYapisiniKaydet(4, 100, dinamikPuan: true, null, Zaman);
        _s.TamamlananAdim.Should().Be(2);
        _s.SoruTamPuanlari.Should().Equal(25, 25, 25, 25);

        Yaz(Soru("1001", 2, 25, 12.5m, 20, 15), Toplam("1002", 72.5m), Toplam("1003", 0));
        _s.PuanlariTamamla(Zaman);

        _s.TamamlananAdim.Should().Be(3);
        Ogrenci("1001").Durum.Should().Be(OgrenciDurumu.Girdi);
        Ogrenci("1001").HamPuan.Should().Be(73, "72,5 yarım yukarı yuvarlanır");
        Ogrenci("1001").SoruPuanlari.Should().Equal(25, 12.5m, 20, 15);
        Ogrenci("1002").HamPuan.Should().Be(73);
        Ogrenci("1002").SoruPuanlari.Should().BeNull();
        Ogrenci("1003").Durum.Should().Be(OgrenciDurumu.Girdi, "0 yazan öğrenci girmiş ve 0 almıştır");
        Ogrenci("1003").HamPuan.Should().Be(0);
        Ogrenci("1004").Durum.Should().Be(OgrenciDurumu.Girmedi);
        Ogrenci("1004").HamPuan.Should().Be(SinavOgrencisi.GirmediPuani);

        _s.NotDuzenlemeyiTamamla(Zaman);
        _s.TamamlananAdim.Should().Be(4);
        _s.KitapcikEslemesiTamam.Should().BeTrue("açık uçluda kitapçık eşleştirmesi yok");
    }

    [Fact]
    public void Bos_puan_yazilinca_kayit_silinir_ve_ogrenci_girmedi_olur()
    {
        ListeYukle("1001");
        _s.SoruYapisiniKaydet(2, 20, true, null, Zaman);
        Yaz(Toplam("1001", 15));

        Yaz(Toplam("1001", null));

        _s.PuanKayitlari.Should().BeEmpty();
        _s.NotYuklemeHatalari().Should().Contain(h => h.StartsWith("Hiçbir öğrencinin puanı girilmedi"));
    }

    [Fact]
    public void Sinif_listesinde_olmayan_numaraya_puan_yazilamaz()
    {
        ListeYukle("1001");

        var yaz = () => Yaz(Toplam("9999", 50));

        yaz.Should().Throw<IsKuraliHatasi>().WithMessage("9999 numaralı öğrenci sınıf listesinde yok.");
    }

    [Fact]
    public void Tam_puani_ya_da_maksimumu_asan_puan_satir_numarasiyla_hata_verir_ve_ileri_gecilmez()
    {
        ListeYukle("1001", "1002");
        _s.SoruYapisiniKaydet(2, 20, false, [5, 15], Zaman);
        Yaz(Soru("1001", 7, 6, 10), Toplam("1002", 21, 8));

        var tablo = _s.NotYuklemeTablosu();

        tablo[0].Hatalar.Should().Equal("Satır 7: S1 puanı (6) sorunun tam puanını (5) aşıyor.");
        tablo[1].Hatalar.Should().Equal("Satır 8: Toplam puan (21) maksimum puanı (20) aşıyor.");
        var ileri = () => _s.PuanlariTamamla(Zaman);
        ileri.Should().Throw<IsKuraliHatasi>().WithMessage("1001 ÖĞRENCİ 1001: Satır 7: S1 puanı*");
    }

    [Fact]
    public void Sinav_notu_soru_toplamiyla_uyusmazsa_uyari_verilir_tamamlamayi_engellemez()
    {
        ListeYukle("1001");
        _s.SoruYapisiniKaydet(2, 20, true, null, Zaman);
        _s.PuanlariYaz([new PuanGirdisi("1001", new AcikUcluPuan([5, 5], 12), 4)], PuanKaynagi.PuanDosyasi, Hoca, Zaman);

        _s.NotYuklemeTablosu()[0].Uyarilar.Should().Equal(
            "Satır 4: SINAVNOTU (12) soru puanlarının toplamıyla (10) uyuşmuyor; soru puanlarının toplamı kullanıldı.");
        _s.PuanlariTamamla(Zaman);
        Ogrenci("1001").HamPuan.Should().Be(10);
    }

    [Fact]
    public void Elle_tam_puan_toplami_maksimuma_esit_olmali_soru_sayisi_listedekiyle_uyusmali()
    {
        ListeYukle("1001");

        var eksik = () => _s.SoruYapisiniKaydet(2, 20, false, [5, 10], Zaman);
        eksik.Should().Throw<IsKuraliHatasi>().WithMessage("*toplamı 15*eşit olmalıdır*");

        Yaz(Soru("1001", 3, 5, 5, 5));
        _s.OnerilenAcikSoruSayisi.Should().Be(3);
        _s.SoruYapisiniKaydet(2, 20, true, null, Zaman);
        _s.NotYuklemeTablosu()[0].Hatalar.Should().Equal("Satır 3: Listede 3 soru puanı var, sınav 2 soruluk.");
    }

    [Fact]
    public void Liste_ya_da_soru_yapisi_degisince_puanlar_korunur_adim_onayi_duser()
    {
        ListeYukle("1001");
        _s.SoruYapisiniKaydet(2, 20, true, null, Zaman);
        Yaz(Toplam("1001", 15));
        _s.PuanlariTamamla(Zaman);

        _s.SoruYapisiniKaydet(2, 30, true, null, Zaman);
        _s.TamamlananAdim.Should().Be(2);
        _s.PuanKayitlari.Should().ContainSingle();

        _s.PuanlariTamamla(Zaman);
        ListeYukle("1002");
        _s.TamamlananAdim.Should().Be(2);
        _s.PuanKayitlari.Should().ContainSingle();
        _s.Ogrenciler.Should().BeEmpty();
    }

    /// <summary>
    /// Elle hesaplanmış örnek (kabul ölçütü 8, açık uçlu): 5 soru, tam puanlar 10/20/20/30/20, ÖÇ1 = S1–S3 (50 puan), ÖÇ2 = S3–S5 (70 puan).
    /// <code>
    ///        S1  S2  S3  S4   S5   Toplam  ÖÇ1              ÖÇ2
    /// 1001   10  15  10  30   5    70      35/50 = %70      45/70 = %64,2857
    /// 1002   5   10  20  0    20   55      35/50 = %70      40/70 = %57,1429
    /// 1003   0   5   0   7,5  2,5  15      5/50  = %10      10/70 = %14,2857
    /// 1004   yalnız SINAVNOTU 79,5 → 80 (çıktı analizine katılmaz)
    /// 1005   boş → girmedi
    /// Sınıf: ÖÇ1 ort. (70+70+10)/3 = %50, ulaşan 2/3; ÖÇ2 ort. 95/210 = %45,238..., ulaşan 2/3.
    /// Sorular: S1 5/10 %50, S2 10/20 %50, S3 10/20 %50, S4 12,5/30 %41,67, S5 9,1667/20 %45,83.
    /// Özet: giren 4, ortalama (70+55+15+80)/4 = 55; başarı (≥60) 2/4 = %50.
    /// </code>
    /// </summary>
    [Fact]
    public void Elle_hesaplanmis_ornekle_cikti_ve_soru_analizi_birebir_ayni()
    {
        ListeYukle("1001", "1002", "1003", "1004", "1005");
        _s.SoruYapisiniKaydet(5, 100, false, [10, 20, 20, 30, 20], Zaman);
        Yaz(Soru("1001", 2, 10, 15, 10, 30, 5), Soru("1002", 3, 5, 10, 20, 0, 20), Soru("1003", 4, 0, 5, 0, 7.5m, 2.5m), Toplam("1004", 79.5m, 5));
        _s.PuanlariTamamla(Zaman);
        _s.NotDuzenlemeyiTamamla(Zaman);
        var oc1 = Guid.NewGuid();
        var oc2 = Guid.NewGuid();
        _s.CiktilariKaydet([new SinavCiktisiGirdisi(oc1, "Birinci çıktı", [1, 2, 3]), new SinavCiktisiGirdisi(oc2, "İkinci çıktı", [3, 4, 5])], Zaman);
        _s.Tamamla(AnalizKurallari.Varsayilan, HarfNotuSemasi.Varsayilan, Zaman);

        var a = _s.AcikUcluAnaliz(AnalizKurallari.Varsayilan);

        a.Ozet.Giren.Should().Be(4);
        a.Ozet.Toplam.Should().Be(5);
        a.Ozet.Ortalama.Should().Be(55);
        a.BasariOrani.Should().Be(50);
        a.SoruBazliOgrenciSayisi.Should().Be(3);
        a.SoruPuansizGirenSayisi.Should().Be(1);
        a.SoruBazliPuanYok.Should().BeFalse();

        a.Ciktilar.Select(c => c.ToplamPuan).Should().Equal(50, 70);
        a.Ciktilar[0].Basari.Ortalama.Should().Be(50);
        a.Ciktilar[0].Basari.UlasanSayisi.Should().Be(2);
        a.Ciktilar[0].Basari.OgrenciSayisi.Should().Be(3);
        a.Ciktilar[1].Basari.Ortalama.Should().BeApproximately(95m / 210 * 100, 0.0000001m);
        a.Ciktilar[1].Basari.UlasanSayisi.Should().Be(2);

        var o1 = a.Ogrenciler.Single(o => o.Satir.Ogrenci.OgrenciNo == "1001");
        o1.CiktiBasarilari.Values.Should().Equal(70m, 45m / 70 * 100);
        a.Ogrenciler.Single(o => o.Satir.Ogrenci.OgrenciNo == "1004").CiktiBasarilari.Values.Should().OnlyContain(v => v == null);

        a.Sorular.Select(s => s.Ortalama).Should().Equal(5m, 10m, 10m, 12.5m, 27.5m / 3);
        a.Sorular.Select(s => s.BasariYuzdesi!.Value).Should().Equal(50m, 50m, 50m, 12.5m / 30 * 100, 27.5m / 3 / 20 * 100);
    }

    [Fact]
    public void Yalniz_toplam_puan_verilmisse_cikti_basarisi_hesaplanamaz_sifir_gosterilmez()
    {
        ListeYukle("1001", "1002");
        _s.SoruYapisiniKaydet(2, 100, true, null, Zaman);
        Yaz(Toplam("1001", 80), Toplam("1002", 40));
        _s.PuanlariTamamla(Zaman);
        _s.NotDuzenlemeyiTamamla(Zaman);
        _s.CiktilariKaydet([new SinavCiktisiGirdisi(Guid.NewGuid(), "Çıktı", [1, 2])], Zaman);

        var a = _s.AcikUcluAnaliz(AnalizKurallari.Varsayilan);

        a.SoruBazliPuanYok.Should().BeTrue();
        a.Ciktilar.Single().Basari.Ortalama.Should().BeNull();
        a.Ciktilar.Single().Basari.UlasanOrani.Should().BeNull();
        a.Sorular.Should().OnlyContain(s => s.Ortalama == null && s.BasariYuzdesi == null);
        a.Ozet.Ortalama.Should().Be(60);
    }
}
