using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Eslestirme;
using Sds.Domain.Optik;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

/// <summary>
/// Sihirbazın 4. adımı (GEREKSINIMLER §7.4): ham puan, ek not kalemleri, elle düzeltme, özet istatistik ve 3. adım yeniden
/// kaydedildiğinde verilerin öğrenci numarasına göre korunması.
/// </summary>
public class NotDuzenlemeTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Hoca = Guid.NewGuid();
    private readonly Sinav _s = new(Guid.NewGuid(), SinavTuru.Vize, SinavFormati.CoktanSecmeli, Guid.NewGuid(), Zaman);

    private const string Ali = "233301014";
    private const string Ayse = "233301015";
    private const string Can = "233301016";
    private const string Deniz = "233301017";

    private SinavDosyasi Dosya(DosyaTuru tur, int sira = 1) =>
        new(_s.Id, tur, sira, tur == DosyaTuru.Optik ? "optik.txt" : "liste.xlsx", 3, Guid.NewGuid(), Zaman, [], []);

    /// <summary>A anahtarı ABCDE, B anahtarı EDCBA; her soru 20 puan.</summary>
    private void OptikYukle(params (string No, string? Kitapcik, string Cevaplar)[] kayitlar) =>
        _s.OptikYukle(
            Dosya(DosyaTuru.Optik),
            OptikFormatAyari.Varsayilan,
            5,
            kayitlar.Select((k, i) => new SinavOptikKaydi(_s.Id, i + 1, k.No, false, "AD " + k.No, k.Kitapcik, "1", k.Cevaplar)),
            Zaman);

    private void ListeYukle(params string[] numaralar)
    {
        var sira = _s.SiradakiListeNo;
        _s.SinifListesiEkle(
            Dosya(DosyaTuru.SinifListesi, sira), numaralar.Select((n, i) => new SinavListeOgrencisi(_s.Id, sira, i + 5, n, "Ad " + n)), Zaman);
    }

    private static CevapAnahtariGirdisi Anahtar(string a = "ABCDE", string b = "EDCBA") =>
        new(100, 5, 2, true, false, [
            new KitapcikGirdisi("A", null, AnahtarMetni.Ayristir(a, false).Cevaplar, [20, 20, 20, 20, 20]),
            new KitapcikGirdisi("B", null, AnahtarMetni.Ayristir(b, false).Cevaplar, [20, 20, 20, 20, 20]),
        ]);

    /// <summary>Ali 80 (A), Ayşe 100 (B), Can 40 (A); Deniz girmedi.</summary>
    private void Hazirla()
    {
        OptikYukle((Ali, "A", "ABCDA"), (Ayse, "B", "EDCBA"), (Can, "A", "AB---"));
        ListeYukle(Ali, Ayse, Can, Deniz);
        _s.CevapAnahtariniKaydet(Anahtar(), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);
    }

    private NotSatiri Satir(string no) => _s.NotTablosu().Single(s => s.Ogrenci.OgrenciNo == no);

    private SinavOptikKaydi Optik(string no) => _s.OptikKayitlari.Single(k => k.OgrenciNo == no);

    private EkNotKalemi Proje() => _s.EkNotKalemiEkle("Proje", EkNotTuru.AgirlikliNot, 30, Hoca, Zaman);

    private EkNotKalemi Sunum() => _s.EkNotKalemiEkle("Sunum", EkNotTuru.EkPuan, null, Hoca, Zaman);

    [Fact]
    public void Eslestirme_tamamlaninca_ham_puan_ogrencinin_kitapcik_anahtariyla_hesaplanir()
    {
        Hazirla();

        Satir(Ali).HamPuan.Should().Be(80);
        Satir(Ayse).HamPuan.Should().Be(100);
        Satir(Can).HamPuan.Should().Be(40);
        Satir(Deniz).HamPuan.Should().Be(SinavOgrencisi.GirmediPuani);
        Satir(Deniz).DuzeltilmisPuan.Should().Be(SinavOgrencisi.GirmediPuani);
        _s.TamamlananAdim.Should().Be(3);
    }

    [Fact]
    public void Ham_puan_tam_sayiya_yuvarlanir()
    {
        OptikYukle((Ali, "A", "ABC--"));
        ListeYukle(Ali);
        // Soru başı 100/6; yalnız ilk iki soru doğru → 33,33 → 33
        var puan = 100m / 6;
        var anahtar = new CevapAnahtariGirdisi(100, 6, 1, true, false, [
            new KitapcikGirdisi("A", null, ["A", "B", "D", "D", "E", "A"], Enumerable.Repeat(puan, 6).ToList()),
        ]);
        _s.CevapAnahtariniKaydet(anahtar, Zaman);
        _s.CevapAnahtariniTamamla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        Satir(Ali).HamPuan.Should().Be(33);
    }

    [Fact]
    public void Kalemler_ayri_ayri_tutulur_ve_duzeltilmis_puana_yansir()
    {
        Hazirla();
        var proje = Proje();
        var sunum = Sunum();

        _s.EkNotDegerleriniYaz(proje.Id, [(Ali, 90), (Ayse, 50)], Hoca, Zaman);
        _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, 5), (Can, -5)], Hoca, Zaman);

        // Ali: 80 × 0,7 + 90 × 0,3 + 5 = 56 + 27 + 5 = 88
        Satir(Ali).DuzeltilmisPuan.Should().Be(88);
        Satir(Ali).Kalemler.Should().BeEquivalentTo(new Dictionary<Guid, decimal?> { [proje.Id] = 90, [sunum.Id] = 5 });
        // Ayşe: 100 × 0,7 + 50 × 0,3 = 85
        Satir(Ayse).DuzeltilmisPuan.Should().Be(85);
        // Can: 40 × 0,7 + 0 − 5 = 23 (projesi girilmemiş → 0)
        Satir(Can).DuzeltilmisPuan.Should().Be(23);
        _s.SiraliKalemler.Select(k => k.Ad).Should().Equal("Proje", "Sunum");
        proje.Degerler.Single(d => d.OgrenciNo == Ali).KullaniciId.Should().Be(Hoca);
    }

    [Fact]
    public void Girmeyen_ogrencinin_degeri_saklanir_ama_uygulanmaz_ve_istatistige_katilmaz()
    {
        Hazirla();
        var sunum = Sunum();

        _s.EkNotDegerleriniYaz(sunum.Id, [(Deniz, 10)], Hoca, Zaman);

        Satir(Deniz).Kalemler[sunum.Id].Should().Be(10);
        Satir(Deniz).DuzeltilmisPuan.Should().Be(SinavOgrencisi.GirmediPuani);
        var ozet = _s.NotIstatistigi();
        ozet.Toplam.Should().Be(4);
        ozet.Giren.Should().Be(3);
        ozet.EnDusuk.Should().Be(40);
    }

    [Fact]
    public void Kalem_degeri_araliginda_olmali_ek_puan_negatif_olabilir()
    {
        Hazirla();
        var proje = Proje();
        var sunum = Sunum();

        FluentActions.Invoking(() => _s.EkNotDegerleriniYaz(proje.Id, [(Ali, 101)], Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("*0 ile 100 arasında*");
        FluentActions.Invoking(() => _s.EkNotDegerleriniYaz(proje.Id, [(Ali, -1)], Hoca, Zaman)).Should().Throw<IsKuraliHatasi>();
        FluentActions.Invoking(() => _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, -101)], Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("*-100 ile 100 arasında*");

        _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, -100), (Ayse, 100)], Hoca, Zaman);
        Satir(Ali).DuzeltilmisPuan.Should().Be(0);
        Satir(Ayse).DuzeltilmisPuan.Should().Be(100);
    }

    [Fact]
    public void Toplu_yazimda_bir_deger_hataliysa_hicbiri_yazilmaz()
    {
        Hazirla();
        var proje = Proje();

        FluentActions.Invoking(() => _s.EkNotDegerleriniYaz(proje.Id, [(Ali, 70), (Ayse, 150)], Hoca, Zaman)).Should().Throw<IsKuraliHatasi>();
        FluentActions.Invoking(() => _s.EkNotDegerleriniYaz(proje.Id, [(Ali, 70), ("999", 50)], Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("999 numaralı öğrenci bu sınavın listesinde yok.");

        proje.Degerler.Should().BeEmpty();
    }

    [Fact]
    public void Bos_deger_yazmak_degeri_siler()
    {
        Hazirla();
        var sunum = Sunum();
        _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, 5)], Hoca, Zaman);

        _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, null)], Hoca, Zaman);

        Satir(Ali).Kalemler[sunum.Id].Should().BeNull();
        Satir(Ali).DuzeltilmisPuan.Should().Be(80);
    }

    [Fact]
    public void Agirliklar_toplami_yuzu_gecemez_yuz_olabilir()
    {
        Hazirla();
        Proje();
        _s.EkNotKalemiEkle("Ödev", EkNotTuru.AgirlikliNot, 70, Hoca, Zaman);

        FluentActions.Invoking(() => _s.EkNotKalemiEkle("Quiz", EkNotTuru.AgirlikliNot, 1, Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Ağırlıklı kalemlerin toplamı %100'ü geçemez (şu an %101).");
        _s.AgirlikToplami.Should().Be(100);
        // Ek puan kaleminin ağırlığı olmaz
        _s.EkNotKalemiEkle("Bonus", EkNotTuru.EkPuan, 50, Hoca, Zaman).Agirlik.Should().BeNull();
    }

    [Fact]
    public void Kalem_adi_bos_olamaz_ve_turkce_harf_buyuk_kucuk_farkiyla_tekrar_edemez()
    {
        Hazirla();
        _s.EkNotKalemiEkle("Ödev", EkNotTuru.EkPuan, null, Hoca, Zaman);

        FluentActions.Invoking(() => _s.EkNotKalemiEkle("  odev ", EkNotTuru.EkPuan, null, Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Bu sınavda 'odev' adlı bir kalem zaten var.");
        FluentActions.Invoking(() => _s.EkNotKalemiEkle("   ", EkNotTuru.EkPuan, null, Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Kalem adı boş olamaz.");
        FluentActions.Invoking(() => _s.EkNotKalemiEkle("Proje", EkNotTuru.AgirlikliNot, 0, Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Kalem_guncellenebilir_degerler_yeni_ture_uymuyorsa_tur_degismez()
    {
        Hazirla();
        var sunum = Sunum();
        _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, -5)], Hoca, Zaman);

        FluentActions.Invoking(() => _s.EkNotKalemiGuncelle(sunum.Id, "Sunum", EkNotTuru.AgirlikliNot, 20, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("*yeni türün aralığına*");

        _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, 60)], Hoca, Zaman);
        _s.EkNotKalemiGuncelle(sunum.Id, "Sunum Notu", EkNotTuru.AgirlikliNot, 20, Zaman);

        // 80 × 0,8 + 60 × 0,2 = 76
        Satir(Ali).DuzeltilmisPuan.Should().Be(76);
        sunum.Ad.Should().Be("Sunum Notu");
    }

    [Fact]
    public void Kalem_silinince_degerleri_de_silinir()
    {
        Hazirla();
        var proje = Proje();
        _s.EkNotDegerleriniYaz(proje.Id, [(Ali, 100)], Hoca, Zaman);

        _s.EkNotKalemiSil(proje.Id, Zaman);

        _s.EkNotKalemleri.Should().BeEmpty();
        Satir(Ali).DuzeltilmisPuan.Should().Be(80);
    }

    [Fact]
    public void Elle_ham_puan_kalemlerden_once_uygulanir_elle_duzeltilmis_puan_en_son_ve_onceliklidir()
    {
        Hazirla();
        var sunum = Sunum();
        _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, 5)], Hoca, Zaman);

        _s.ElleDuzelt(Ali, PuanAlani.HamPuan, 84, "İtiraz: 3. soru", Hoca, Zaman);

        Satir(Ali).HesaplananHam.Should().Be(80);
        Satir(Ali).HamPuan.Should().Be(84);
        Satir(Ali).DuzeltilmisPuan.Should().Be(89);

        _s.ElleDuzelt(Ali, PuanAlani.DuzeltilmisPuan, 70, null, Hoca, Zaman);

        Satir(Ali).HesaplananDuzeltilmis.Should().Be(89);
        Satir(Ali).DuzeltilmisPuan.Should().Be(70);
    }

    [Fact]
    public void Elle_duzeltme_gecmisi_tutulur_ve_kaldirilabilir()
    {
        Hazirla();
        var kim = Guid.NewGuid();

        _s.ElleDuzelt(Ali, PuanAlani.HamPuan, 84, "İtiraz", kim, Zaman);
        _s.ElleDuzelt(Ali, PuanAlani.HamPuan, 86, "İkinci itiraz", kim, Zaman.AddHours(1));
        _s.ElleDuzelt(Ali, PuanAlani.HamPuan, null, null, kim, Zaman.AddHours(2));

        Satir(Ali).HamPuan.Should().Be(80);
        Satir(Ali).HamDuzeltmesi.Should().BeNull();
        _s.ElleDuzeltmeler.OrderBy(d => d.Sira).Select(d => $"{d.EskiPuan}>{d.YeniPuan}:{d.Aciklama}")
            .Should().Equal("80>84:İtiraz", "84>86:İkinci itiraz", "86>:");
        _s.ElleDuzeltmeler.Should().OnlyContain(d => d.KullaniciId == kim && d.HesaplananPuan == 80);
        FluentActions.Invoking(() => _s.ElleDuzelt(Ali, PuanAlani.HamPuan, null, null, kim, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Bu puan elle düzeltilmemiş.");
    }

    [Fact]
    public void Elle_puan_sifir_ile_maks_arasinda_tam_sayi_olmali()
    {
        Hazirla();

        FluentActions.Invoking(() => _s.ElleDuzelt(Ali, PuanAlani.HamPuan, 101, null, Hoca, Zaman)).Should().Throw<IsKuraliHatasi>();
        FluentActions.Invoking(() => _s.ElleDuzelt(Ali, PuanAlani.HamPuan, 70.5m, null, Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Puan 0 ile 100 arasında bir tam sayı olmalıdır.");
    }

    // ---- "Girmedi" görünen öğrenciye elle puan (optik kağıdı okunamadı / kayboldu) ----

    [Fact]
    public void Girmedi_gorunen_ogrenciye_aciklamasiz_puan_girilemez()
    {
        Hazirla();

        FluentActions.Invoking(() => _s.ElleDuzelt(Deniz, PuanAlani.HamPuan, 70, "  ", Hoca, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Sınava girmedi görünen öğrenciye puan girerken açıklama zorunludur*");
        Satir(Deniz).Girdi.Should().BeFalse();
        _s.ElleDuzeltmeler.Should().BeEmpty();
    }

    [Fact]
    public void Girmedi_gorunen_ogrenciye_elle_ham_puan_girilince_girdi_sayilir_kalemler_uygulanir_istatistige_katilir()
    {
        Hazirla();
        var sunum = Sunum();
        _s.EkNotDegerleriniYaz(sunum.Id, [(Deniz, 10)], Hoca, Zaman);
        _s.NotIstatistigi().Giren.Should().Be(3);

        _s.ElleDuzelt(Deniz, PuanAlani.HamPuan, 70, "Optik kağıdı okunamadı", Hoca, Zaman);

        var d = Satir(Deniz);
        d.Girdi.Should().BeTrue();
        d.ElleGirdi.Should().BeTrue();
        d.Ogrenci.Durum.Should().Be(OgrenciDurumu.Girmedi, "optik kaydı hâlâ yok");
        d.HamPuan.Should().Be(70);
        d.DuzeltilmisPuan.Should().Be(80, "saklı sunum puanı artık uygulanır");
        d.HamDegisti.Should().BeFalse();
        var o = _s.NotIstatistigi();
        o.Toplam.Should().Be(4);
        o.Giren.Should().Be(4);
        o.EnDusuk.Should().Be(40);
        o.Ortalama.Should().Be((80 + 100 + 40 + 80) / 4m);

        var kayit = _s.ElleDuzeltmeler.Single();
        kayit.GirmeyeneGirildi.Should().BeTrue();
        kayit.EskiPuan.Should().BeNull("öğrencinin önceden puanı yoktu");
        kayit.YeniPuan.Should().Be(70);
        kayit.HesaplananPuan.Should().BeNull();
        kayit.Aciklama.Should().Be("Optik kağıdı okunamadı");
        kayit.KullaniciId.Should().Be(Hoca);
    }

    [Fact]
    public void Girmedi_gorunen_ogrenciye_yalniz_duzeltilmis_puan_girilebilir()
    {
        Hazirla();
        Sunum();

        _s.ElleDuzelt(Deniz, PuanAlani.DuzeltilmisPuan, 55, "Kağıt kayboldu, sınav tutanağından", Hoca, Zaman);

        var d = Satir(Deniz);
        d.Girdi.Should().BeTrue();
        d.HamPuan.Should().Be(SinavOgrencisi.GirmediPuani, "ham puan yok");
        d.DuzeltilmisPuan.Should().Be(55);
        _s.NotIstatistigi().Giren.Should().Be(4);
    }

    [Fact]
    public void Girmeyen_ogrencinin_elle_puani_kaldirilinca_yeniden_girmedi_olur()
    {
        Hazirla();
        _s.ElleDuzelt(Deniz, PuanAlani.HamPuan, 70, "Optik kağıdı okunamadı", Hoca, Zaman);

        _s.ElleDuzelt(Deniz, PuanAlani.HamPuan, null, "Yanlış öğrenciye girilmiş", Hoca, Zaman);

        Satir(Deniz).Girdi.Should().BeFalse();
        Satir(Deniz).DuzeltilmisPuan.Should().Be(SinavOgrencisi.GirmediPuani);
        _s.NotIstatistigi().Giren.Should().Be(3);
        _s.ElleDuzeltmeler.OrderBy(d => d.Sira).Select(d => $"{d.EskiPuan}>{d.YeniPuan}:{d.Aciklama}")
            .Should().Equal(">70:Optik kağıdı okunamadı", "70>:Yanlış öğrenciye girilmiş");
    }

    [Fact]
    public void Girmeyen_ogrenciye_girilen_puan_eslestirme_yeniden_kaydedilince_korunur()
    {
        Hazirla();
        _s.ElleDuzelt(Deniz, PuanAlani.HamPuan, 70, "Optik kağıdı okunamadı", Hoca, Zaman);

        _s.EslestirmeyiSifirla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        Satir(Deniz).Girdi.Should().BeTrue();
        Satir(Deniz).HamPuan.Should().Be(70);
    }

    [Fact]
    public void Kayip_kagit_sonradan_optikte_bulunursa_elle_puan_kalir_ve_hesaplananin_degistigi_isaretlenir()
    {
        Hazirla();
        _s.ElleDuzelt(Deniz, PuanAlani.HamPuan, 70, "Optik kağıdı okunamadı", Hoca, Zaman);

        OptikYukle((Ali, "A", "ABCDA"), (Ayse, "B", "EDCBA"), (Can, "A", "AB---"), (Deniz, "A", "ABC--"));
        _s.CevapAnahtariniTamamla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        var d = Satir(Deniz);
        d.Ogrenci.Durum.Should().Be(OgrenciDurumu.Girdi);
        d.ElleGirdi.Should().BeFalse();
        d.HesaplananHam.Should().Be(60);
        d.HamPuan.Should().Be(70);
        d.HamDegisti.Should().BeTrue("elle girildiğinde hesaplanan puan yoktu; hoca kontrol edip düzeltmeyi kaldırabilir");
    }

    [Fact]
    public void Ozet_istatistik_duzeltilmis_puanlardan_hesaplanir()
    {
        Hazirla();
        _s.ElleDuzelt(Can, PuanAlani.DuzeltilmisPuan, 60, null, Hoca, Zaman);

        var o = _s.NotIstatistigi();

        // 80, 100, 60
        o.Ortalama.Should().Be(80);
        o.Medyan.Should().Be(80);
        o.StdSapma.Should().Be(20);
        o.EnYuksek.Should().Be(100);
        o.EnDusuk.Should().Be(60);
    }

    [Fact]
    public void Dorduncu_adim_tamamlaninca_adim_dort_olur_herhangi_bir_degisiklik_onayi_dusurur()
    {
        Hazirla();

        _s.NotDuzenlemeyiTamamla(Zaman);
        _s.TamamlananAdim.Should().Be(4);

        Sunum();
        _s.TamamlananAdim.Should().Be(3);
    }

    [Fact]
    public void Eslestirme_tamamlanmadan_not_duzenlenemez()
    {
        OptikYukle((Ali, "A", "ABCDA"));
        ListeYukle(Ali);
        _s.CevapAnahtariniKaydet(Anahtar(), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);

        FluentActions.Invoking(Sunum).Should().Throw<IsKuraliHatasi>().WithMessage("Önce veri eşleştirme adımını tamamlayın.");
    }

    [Fact]
    public void Sifirla_kalemleri_siler_elle_duzeltmeleri_gecmisi_koruyarak_kaldirir()
    {
        Hazirla();
        Proje();
        _s.ElleDuzelt(Ali, PuanAlani.HamPuan, 90, null, Hoca, Zaman);

        _s.NotDuzenlemeyiSifirla(Hoca, Zaman);

        _s.EkNotKalemleri.Should().BeEmpty();
        Satir(Ali).HamPuan.Should().Be(80);
        _s.ElleDuzeltmeler.Should().HaveCount(2);
    }

    // ---- Aşama 4'te not edilen sorun: 3. adım yeniden kaydedilince hocanın girdikleri korunur ----

    /// <summary>Ali'ye proje + sunum + elle ham puan, Ayşe'ye elle düzeltilmiş puan, Deniz'e (girmedi) sunum.</summary>
    private (EkNotKalemi Proje, EkNotKalemi Sunum) HocaGirdileri()
    {
        var proje = Proje();
        var sunum = Sunum();
        _s.EkNotDegerleriniYaz(proje.Id, [(Ali, 90), (Ayse, 50)], Hoca, Zaman);
        _s.EkNotDegerleriniYaz(sunum.Id, [(Ali, 5), (Deniz, 10)], Hoca, Zaman);
        _s.ElleDuzelt(Ali, PuanAlani.HamPuan, 84, "İtiraz", Hoca, Zaman);
        _s.ElleDuzelt(Ayse, PuanAlani.DuzeltilmisPuan, 95, null, Hoca, Zaman);
        _s.NotDuzenlemeyiTamamla(Zaman);
        return (proje, sunum);
    }

    private void HocaGirdileriYerinde(EkNotKalemi proje, EkNotKalemi sunum)
    {
        _s.EkNotKalemleri.Should().HaveCount(2);
        Satir(Ali).Kalemler.Should().BeEquivalentTo(new Dictionary<Guid, decimal?> { [proje.Id] = 90, [sunum.Id] = 5 });
        Satir(Ali).HamPuan.Should().Be(84);
        // 84 × 0,7 + 90 × 0,3 + 5 = 58,8 + 27 + 5 = 90,8 → 91
        Satir(Ali).DuzeltilmisPuan.Should().Be(91);
        Satir(Ayse).Kalemler[proje.Id].Should().Be(50);
        Satir(Ayse).DuzeltilmisPuan.Should().Be(95);
        Satir(Deniz).Kalemler[sunum.Id].Should().Be(10);
    }

    [Fact]
    public void Eslestirme_geri_alinip_yeniden_kaydedilince_ek_notlar_ve_elle_duzeltmeler_numaraya_gore_korunur()
    {
        Hazirla();
        var (proje, sunum) = HocaGirdileri();
        var eskiOgrenciIdleri = _s.Ogrenciler.Select(o => o.Id).ToList();

        _s.EslesmeyiCoz(Optik(Ali).Id, Zaman);
        _s.TamamlananAdim.Should().Be(2);
        _s.NotTablosu().Should().BeEmpty();
        _s.Eslestir(Optik(Ali).Id, _s.ListeOgrencileri.Single(l => l.OgrenciNo == Ali).Id, EslesmeKaynagi.Elle, Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        _s.Ogrenciler.Select(o => o.Id).Should().NotIntersectWith(eskiOgrenciIdleri, "öğrenciler baştan oluştu");
        HocaGirdileriYerinde(proje, sunum);
        _s.TamamlananAdim.Should().Be(3, "4. adımın yalnızca onayı düşer");
    }

    [Fact]
    public void Eslestirme_sifirlanip_yeniden_kaydedilince_veriler_korunur()
    {
        Hazirla();
        var (proje, sunum) = HocaGirdileri();

        _s.EslestirmeyiSifirla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        HocaGirdileriYerinde(proje, sunum);
    }

    [Fact]
    public void Sinif_listesi_ve_optik_yeniden_yuklenince_veriler_korunur()
    {
        Hazirla();
        var (proje, sunum) = HocaGirdileri();

        _s.SinifListesiSil(1, Zaman);
        ListeYukle(Deniz, Can, Ayse, Ali);
        OptikYukle((Ali, "A", "ABCDA"), (Ayse, "B", "EDCBA"), (Can, "A", "AB---"));
        _s.CevapAnahtariniTamamla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        HocaGirdileriYerinde(proje, sunum);
    }

    [Fact]
    public void Cevap_anahtari_sifirlanip_yeniden_girilince_veriler_korunur()
    {
        Hazirla();
        var (proje, sunum) = HocaGirdileri();

        _s.CevapAnahtariniSifirla(Zaman);
        _s.CevapAnahtariniKaydet(Anahtar(), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        HocaGirdileriYerinde(proje, sunum);
    }

    [Fact]
    public void Listeden_cikan_ogrencinin_degerleri_saklanir_geri_gelince_yeniden_uygulanir()
    {
        Hazirla();
        var (proje, sunum) = HocaGirdileri();

        _s.SinifListesiSil(1, Zaman);
        ListeYukle(Ayse, Can, Deniz);
        // Ali'nin optik kaydı eşleşmeden kaldı: göz ardı edilip kaydedilir
        _s.GozArdiEt([Optik(Ali).Id], [], true, Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        _s.NotTablosu().Select(s => s.Ogrenci.OgrenciNo).Should().NotContain(Ali);
        _s.TablodaOlmayanNumaralar().Should().Equal(Ali);

        _s.SinifListesiSil(1, Zaman);
        ListeYukle(Ali, Ayse, Can, Deniz);
        _s.EslestirmeyiTamamla(Zaman);

        _s.TablodaOlmayanNumaralar().Should().BeEmpty();
        HocaGirdileriYerinde(proje, sunum);
    }

    /// <summary>Öğrenci girmişken yapılan düzeltme optik kaydının puanını düzeltir; kayıt başkasınınsa uygulanmamalı.</summary>
    [Fact]
    public void Girmis_ogrenci_girmedi_olursa_degerleri_ve_o_zamanki_duzeltmesi_saklanir_ama_uygulanmaz()
    {
        Hazirla();
        var (proje, _) = HocaGirdileri();

        _s.EslesmeyiCoz(Optik(Ali).Id, Zaman);
        _s.GozArdiEt([Optik(Ali).Id], [], true, Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        Satir(Ali).Girdi.Should().BeFalse();
        Satir(Ali).DuzeltilmisPuan.Should().Be(SinavOgrencisi.GirmediPuani);
        Satir(Ali).Kalemler[proje.Id].Should().Be(90);
        Satir(Ali).HamDuzeltmesi!.YeniPuan.Should().Be(84);
        _s.NotIstatistigi().Giren.Should().Be(2);
    }

    [Fact]
    public void Anahtar_duzeltilince_ham_puanlar_yeniden_hesaplanir_elle_duzeltilen_ogrenci_isaretlenir()
    {
        Hazirla();
        _s.ElleDuzelt(Ali, PuanAlani.HamPuan, 84, null, Hoca, Zaman);
        Satir(Ali).HamDegisti.Should().BeFalse();

        // 5. sorunun cevabı A olarak düzeltilir: Ali 100, Can 40
        _s.CevapAnahtariniKaydet(Anahtar(a: "ABCDA"), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);

        _s.TamamlananAdim.Should().Be(3, "eşleştirmeyi etkilemeyen anahtar değişikliğinde eşleştirme korunur");
        Satir(Ali).HesaplananHam.Should().Be(100);
        Satir(Ali).HamPuan.Should().Be(84);
        Satir(Ali).HamDegisti.Should().BeTrue();
        Satir(Can).HamPuan.Should().Be(40);
    }
}
