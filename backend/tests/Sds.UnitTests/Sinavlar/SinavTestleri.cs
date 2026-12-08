using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Eslestirme;
using Sds.Domain.Optik;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

/// <summary>Sihirbazın adımları arasındaki geçişler ve geri dönüp değişiklik yapıldığında sıfırlanan veriler.</summary>
public class SinavTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
    private readonly Sinav _s = new(Guid.NewGuid(), SinavTuru.Vize, SinavFormati.CoktanSecmeli, Guid.NewGuid(), Zaman);

    private SinavDosyasi Dosya(DosyaTuru tur, int sira = 1) =>
        new(_s.Id, tur, sira, tur == DosyaTuru.Optik ? "optik.txt" : "liste.xlsx", 3, Guid.NewGuid(), Zaman, [], []);

    /// <summary>Satır 1 anahtar satırı; diğerleri (no, ad, kitapçık).</summary>
    private void OptikYukle(params (string No, string Ad, string? Kitapcik)[] kayitlar)
    {
        var satirlar = new List<SinavOptikKaydi> { new(_s.Id, 1, "000000000", false, "CEVAP ANAHTARI", "A", "1", "ABCDE") };
        satirlar.AddRange(kayitlar.Select((k, i) =>
            new SinavOptikKaydi(_s.Id, i + 2, k.No, k.No.StartsWith("BOS"), k.Ad, k.Kitapcik, "1", "ABCDA")));
        _s.OptikYukle(Dosya(DosyaTuru.Optik), OptikFormatAyari.Varsayilan, 5, satirlar, Zaman);
    }

    private void ListeYukle(params (string No, string Ad)[] ogrenciler)
    {
        var sira = _s.SiradakiListeNo;
        _s.SinifListesiEkle(
            Dosya(DosyaTuru.SinifListesi, sira),
            ogrenciler.Select((o, i) => new SinavListeOgrencisi(_s.Id, sira, i + 5, o.No, o.Ad)),
            Zaman);
    }

    private static CevapAnahtariGirdisi Anahtar(int kitapcikSayisi = 1, int? kaynak = 1, bool dinamik = true, string a = "ABCDE") =>
        new(100, 5, kitapcikSayisi, dinamik, false, Kitapciklar.Harfler(kitapcikSayisi)
            .Select((h, i) => new KitapcikGirdisi(h, i == 0 ? kaynak : null, AnahtarMetni.Ayristir(a, false).Cevaplar, [20, 20, 20, 20, 20]))
            .ToList());

    private void Hazirla(int kitapcikSayisi = 1)
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"), ("043301078", "ŞERİFE ÇAKIR", "B"), ("BOS-01", "ÖZLEM YAVUZ", null));
        ListeYukle(("233301014", "Ali Yılmaz"), ("243301078", "Şerife Çakır"), ("233301044", "Özlem Yavuz"), ("233301056", "Oğuz Gül"));
        _s.CevapAnahtariniKaydet(Anahtar(kitapcikSayisi), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);
    }

    private SinavOptikKaydi Optik(string no) => _s.OptikKayitlari.Single(k => k.OgrenciNo == no);

    private SinavListeOgrencisi Liste(string no) => _s.ListeOgrencileri.Single(o => o.OgrenciNo == no);

    [Fact]
    public void Yeni_sinav_bos_taslaktir()
    {
        _s.Durum.Should().Be(SinavDurumu.Taslak);
        _s.TamamlananAdim.Should().Be(0);
        _s.CevapAnahtari.Should().BeNull();
    }

    [Fact]
    public void Optik_ve_sinif_listesi_yuklenince_birinci_adim_tamamlanir()
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"));
        _s.TamamlananAdim.Should().Be(0);

        ListeYukle(("233301014", "Ali Yılmaz"));

        _s.TamamlananAdim.Should().Be(1);
        _s.OnerilenSoruSayisi.Should().Be(5);
        _s.OptikFormati.Should().Be(OptikFormatAyari.Varsayilan);
    }

    [Fact]
    public void En_fazla_iki_sinif_listesi_yuklenir_kaldirilan_listenin_sirasi_bosalir()
    {
        ListeYukle(("233301014", "Ali Yılmaz"));
        ListeYukle(("233301015", "Ayşe Kaya"));

        _s.SiradakiListeNo.Should().Be(0);
        FluentActions.Invoking(() => _s.SinifListesiEkle(Dosya(DosyaTuru.SinifListesi, 3), [], Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("En fazla 2 sınıf listesi*");

        _s.SinifListesiSil(1, Zaman);

        _s.SiradakiListeNo.Should().Be(1);
        _s.EtkinListe.Select(o => o.OgrenciNo).Should().Equal("233301015");
    }

    [Fact]
    public void Iki_listede_farkli_adla_gecen_numara_etkin_listeye_girmez()
    {
        ListeYukle(("233301014", "Ali Yılmaz"), ("233301016", "Can Er"));
        ListeYukle(("233301014", "Veli Kaya"));

        _s.EtkinListe.Select(o => o.OgrenciNo).Should().Equal("233301016");
        _s.ListeBirlesimi().Hatalar.Should().ContainSingle();
    }

    [Fact]
    public void Dosyalar_eksikken_cevap_anahtari_kaydedilemez()
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"));

        FluentActions.Invoking(() => _s.CevapAnahtariniKaydet(Anahtar(), Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Önce optik dosyasını ve sınıf listesini yükleyin.");
    }

    [Fact]
    public void Eksik_anahtar_taslak_olarak_kaydedilir_ama_adim_tamamlanmaz()
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"));
        ListeYukle(("233301014", "Ali Yılmaz"));

        _s.CevapAnahtariniKaydet(Anahtar(kaynak: null, a: "AB---"), Zaman);

        _s.CevapAnahtari!.Kitapciklar[0].Cevaplar.Should().Equal("A", "B", "", "", "");
        FluentActions.Invoking(() => _s.CevapAnahtariniTamamla(Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("A kitapçığında cevabı girilmemiş sorular var: 3, 4, 5.");
        _s.TamamlananAdim.Should().Be(1);
    }

    [Fact]
    public void Anahtar_tamamlaninca_numarasi_tutanlar_otomatik_eslesir_ve_anahtar_satiri_ogrenci_sayilmaz()
    {
        Hazirla();

        _s.TamamlananAdim.Should().Be(2);
        _s.AnahtarSatirlari.Should().Equal(1);
        _s.OgrenciOptikKayitlari.Select(k => k.SatirNo).Should().Equal(2, 3, 4);
        Optik("233301014").EslesenListeOgrenciId.Should().Be(Liste("233301014").Id);
        Optik("233301014").EslesmeKaynagi.Should().Be(EslesmeKaynagi.Otomatik);
        _s.Oneriler().Should().BeEquivalentTo([
            new EslesmeOnerisi(Optik("043301078").Id, Liste("243301078").Id, OneriTuru.BenzerNumara),
            new EslesmeOnerisi(Optik("BOS-01").Id, Liste("233301044").Id, OneriTuru.BenzerAd),
        ]);
    }

    [Fact]
    public void Anahtarda_degisiklik_adimi_yeniden_onaya_dusurur_ama_eslestirmeyi_korur()
    {
        Hazirla();
        _s.Eslestir(Optik("BOS-01").Id, Liste("233301044").Id, EslesmeKaynagi.Elle, Zaman);

        _s.CevapAnahtariniKaydet(Anahtar(a: "ABCDD"), Zaman);

        _s.TamamlananAdim.Should().Be(1);
        Optik("BOS-01").EslesenListeOgrenciId.Should().NotBeNull();
        _s.CevapAnahtariniTamamla(Zaman);
        Optik("BOS-01").EslesenListeOgrenciId.Should().Be(Liste("233301044").Id);
    }

    [Fact]
    public void Ayni_anahtarin_yeniden_kaydedilmesi_onayi_bozmaz()
    {
        Hazirla();

        _s.CevapAnahtariniKaydet(Anahtar(), Zaman);

        _s.TamamlananAdim.Should().Be(2);
    }

    [Fact]
    public void Anahtar_satiri_ya_da_kitapcik_sayisi_degisirse_eslestirme_sifirlanir()
    {
        Hazirla();
        _s.Eslestir(Optik("BOS-01").Id, Liste("233301044").Id, EslesmeKaynagi.Elle, Zaman);

        _s.CevapAnahtariniKaydet(Anahtar(kitapcikSayisi: 2), Zaman);

        _s.EslestirmeBaslatildi.Should().BeFalse();
        Optik("BOS-01").EslesenListeOgrenciId.Should().BeNull();
        _s.CevapAnahtariniTamamla(Zaman);
        Optik("233301014").EslesenListeOgrenciId.Should().NotBeNull();
        Optik("BOS-01").EslesenListeOgrenciId.Should().BeNull();

        _s.CevapAnahtariniKaydet(Anahtar(kitapcikSayisi: 2, kaynak: null), Zaman);

        _s.OgrenciOptikKayitlari.Should().HaveCount(3, "anahtar numaralı satır anahtar olarak seçilmese de öğrenci sayılmaz");
        _s.EslestirmeBaslatildi.Should().BeFalse();
    }

    [Fact]
    public void Optik_yeniden_yuklenirse_anahtar_korunur_ama_secilen_satir_ve_eslestirme_temizlenir()
    {
        Hazirla();

        OptikYukle(("233301014", "ALİ YILMAZ", "A"));

        _s.CevapAnahtari!.Kitapciklar[0].KaynakSatirNo.Should().BeNull();
        _s.CevapAnahtari.Kitapciklar[0].Cevaplar.Should().Equal("A", "B", "C", "D", "E");
        _s.TamamlananAdim.Should().Be(1);
        _s.EslestirmeBaslatildi.Should().BeFalse();
    }

    [Fact]
    public void Sinif_listesi_degisirse_eslestirme_bastan_kurulur()
    {
        Hazirla();
        _s.Eslestir(Optik("BOS-01").Id, Liste("233301044").Id, EslesmeKaynagi.Elle, Zaman);

        ListeYukle(("233301099", "Yeni Öğrenci"));

        _s.TamamlananAdim.Should().Be(2);
        Optik("BOS-01").EslesenListeOgrenciId.Should().BeNull();
        Optik("233301014").EslesenListeOgrenciId.Should().NotBeNull();
    }

    [Fact]
    public void Anahtar_tamamlanmadan_eslestirme_yapilamaz()
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"));
        ListeYukle(("233301014", "Ali Yılmaz"));

        FluentActions.Invoking(() => _s.EslestirmeyiTamamla(Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Önce cevap anahtarı adımını tamamlayın.");
    }

    [Fact]
    public void Eslesmemis_optik_kaydi_varken_adim_tamamlanmaz()
    {
        Hazirla();

        _s.EslestirmeTamamlanmaHatalari().Should().ContainSingle().Which.Should().StartWith("2 optik kaydı eşleştirilmedi.");
        FluentActions.Invoking(() => _s.EslestirmeyiTamamla(Zaman)).Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Eslesmis_ya_da_goz_ardi_edilmis_kayit_tekrar_eslesmez_goz_ardi_edilen_eslesmez()
    {
        Hazirla();
        var ali = Optik("233301014");

        FluentActions.Invoking(() => _s.Eslestir(ali.Id, Liste("233301056").Id, EslesmeKaynagi.Elle, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("*zaten eşleştirilmiş*");
        FluentActions.Invoking(() => _s.Eslestir(Optik("BOS-01").Id, Liste("233301014").Id, EslesmeKaynagi.Elle, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("233301014 numaralı öğrenci zaten eşleştirilmiş.");
        FluentActions.Invoking(() => _s.GozArdiEt([ali.Id], [], true, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Eşleşmiş kayıt göz ardı edilemez*");

        _s.GozArdiEt([], [Liste("233301056").Id], true, Zaman);
        FluentActions.Invoking(() => _s.Eslestir(Optik("BOS-01").Id, Liste("233301056").Id, EslesmeKaynagi.Elle, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Göz ardı edilen kayıt*");
    }

    [Fact]
    public void Numarasi_tutmayan_kayda_ad_benzerligiyle_oneri_yapilir_onaylaninca_eslesir()
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"), ("987654321", "OGUZ GUL", "A"), ("BOS-01", "ÖZLEM YAVUZ", null));
        ListeYukle(("233301014", "Ali Yılmaz"), ("233301044", "Özlem Yavuz"), ("233301056", "Oğuz Gül"));
        _s.CevapAnahtariniKaydet(Anahtar(), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);

        _s.Oneriler().Should().BeEquivalentTo([
            new EslesmeOnerisi(Optik("987654321").Id, Liste("233301056").Id, OneriTuru.BenzerAd),
            new EslesmeOnerisi(Optik("BOS-01").Id, Liste("233301044").Id, OneriTuru.BenzerAd),
        ]);

        _s.Eslestir(Optik("987654321").Id, Liste("233301056").Id, EslesmeKaynagi.Oneri, Zaman);

        Optik("987654321").EslesmeKaynagi.Should().Be(EslesmeKaynagi.Oneri);
        _s.Oneriler().Should().ContainSingle().Which.OptikId.Should().Be(Optik("BOS-01").Id);
    }

    [Fact]
    public void Benzer_numara_onerisi_olan_kayit_ad_onerisine_girmez()
    {
        Hazirla();

        _s.Oneriler().Where(o => o.OptikId == Optik("043301078").Id).Should().ContainSingle()
            .Which.Tur.Should().Be(OneriTuru.BenzerNumara);
    }

    [Fact]
    public void Oneri_olarak_yalnizca_gercek_oneriler_onaylanir()
    {
        Hazirla();

        FluentActions.Invoking(() => _s.Eslestir(Optik("BOS-01").Id, Liste("233301056").Id, EslesmeKaynagi.Oneri, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Bu eşleştirme bir öneri değil*");
        FluentActions.Invoking(() => _s.Eslestir(Optik("BOS-01").Id, Liste("233301044").Id, EslesmeKaynagi.Otomatik, Zaman))
            .Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Anahtar_satiri_eslestirmede_kullanilamaz()
    {
        Hazirla();

        FluentActions.Invoking(() => _s.Eslestir(Optik("000000000").Id, Liste("233301056").Id, EslesmeKaynagi.Elle, Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Optik kaydı bulunamadı.");
    }

    [Fact]
    public void Geri_al_eslesmeyi_cozer_otomatik_eslesmeler_de_cozulebilir()
    {
        Hazirla();
        var ali = Optik("233301014");

        _s.EslesmeyiCoz(ali.Id, Zaman);

        ali.EslesenListeOgrenciId.Should().BeNull();
        FluentActions.Invoking(() => _s.EslesmeyiCoz(ali.Id, Zaman)).Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Sifirla_elle_yapilanlari_siler_tam_eslesmeleri_yeniden_kurar()
    {
        Hazirla();
        _s.Eslestir(Optik("BOS-01").Id, Liste("233301044").Id, EslesmeKaynagi.Elle, Zaman);
        _s.GozArdiEt([Optik("043301078").Id], [], true, Zaman);
        _s.EslesmeyiCoz(Optik("233301014").Id, Zaman);

        _s.EslestirmeyiSifirla(Zaman);

        Optik("BOS-01").EslesenListeOgrenciId.Should().BeNull();
        Optik("043301078").GozArdi.Should().BeFalse();
        Optik("233301014").EslesenListeOgrenciId.Should().NotBeNull();
    }

    [Fact]
    public void Tamamlaninca_eslesenler_girdi_optikte_olmayanlar_girmedi_goz_ardi_edilenler_goz_ardi_olur()
    {
        Hazirla();
        _s.Eslestir(Optik("043301078").Id, Liste("243301078").Id, EslesmeKaynagi.Oneri, Zaman);
        _s.GozArdiEt([Optik("BOS-01").Id], [], true, Zaman);

        _s.EslestirmeyiTamamla(Zaman);

        _s.TamamlananAdim.Should().Be(3);
        _s.Ogrenciler.Select(o => (o.OgrenciNo, o.Durum, o.HamPuan)).Should().Equal(
            ("233301014", OgrenciDurumu.Girdi, (decimal?)80),
            ("243301078", OgrenciDurumu.Girdi, 80),
            ("233301044", OgrenciDurumu.Girmedi, SinavOgrencisi.GirmediPuani),
            ("233301056", OgrenciDurumu.Girmedi, SinavOgrencisi.GirmediPuani),
            ("BOS-01", OgrenciDurumu.GozArdi, null));
        var serife = _s.Ogrenciler.Single(o => o.OgrenciNo == "243301078");
        serife.AdSoyad.Should().Be("Şerife Çakır");
        serife.OptikSatirNo.Should().Be(3);
        serife.Cevaplar.Should().Be("ABCDA");
        serife.Kitapcik.Should().Be("A");
        serife.EslesmeKaynagi.Should().Be(EslesmeKaynagi.Oneri);
    }

    [Fact]
    public void Tamamlandiktan_sonra_eslestirme_degisirse_adim_yeniden_onay_ister()
    {
        Hazirla();
        _s.GozArdiEt([Optik("043301078").Id, Optik("BOS-01").Id], [], true, Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        _s.GozArdiEt([Optik("BOS-01").Id], [], false, Zaman);

        _s.TamamlananAdim.Should().Be(2);
        _s.Ogrenciler.Should().BeEmpty();
    }

    [Fact]
    public void Coklu_kitapcikta_kitapcigi_belirsiz_kayit_secilmeden_tamamlanmaz()
    {
        Hazirla(kitapcikSayisi: 2);
        _s.AnahtarUyarilari().Should().ContainSingle(u => u.StartsWith("1 optik kaydının kitapçık bilgisi boş"));
        _s.Eslestir(Optik("043301078").Id, Liste("243301078").Id, EslesmeKaynagi.Oneri, Zaman);
        _s.Eslestir(Optik("BOS-01").Id, Liste("233301044").Id, EslesmeKaynagi.Elle, Zaman);

        _s.EslestirmeTamamlanmaHatalari().Should().ContainSingle().Which.Should().StartWith("1 eşleşmiş kaydın kitapçığı belirsiz.");

        FluentActions.Invoking(() => _s.KitapcikSec(Optik("BOS-01").Id, "C", Zaman)).Should().Throw<IsKuraliHatasi>();
        _s.KitapcikSec(Optik("BOS-01").Id, "b", Zaman);
        _s.EslestirmeyiTamamla(Zaman);

        _s.Ogrenciler.Single(o => o.OgrenciNo == "233301044").Kitapcik.Should().Be("B");
        _s.Ogrenciler.Single(o => o.OgrenciNo == "243301078").Kitapcik.Should().Be("B");
    }

    [Fact]
    public void Tek_kitapcikli_sinavda_kitapcik_secilemez_herkes_A_sayilir()
    {
        Hazirla();

        _s.AnahtarUyarilari().Should().BeEmpty();
        FluentActions.Invoking(() => _s.KitapcikSec(Optik("BOS-01").Id, "A", Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Sınav tek kitapçıklı*");
        _s.EtkinKitapcik(Optik("043301078")).Should().Be("A");
    }

    [Fact]
    public void Anahtar_uyarilari_soru_sayisi_farkini_ve_secilen_satirin_kitapcigini_soyler()
    {
        Hazirla(kitapcikSayisi: 2);
        var b = Anahtar(kitapcikSayisi: 2);
        var kitapciklar = new[] { b.Kitapciklar[0] with { KaynakSatirNo = 3 }, b.Kitapciklar[1] };

        _s.CevapAnahtariniKaydet(b with { SoruSayisi = 4, Kitapciklar = kitapciklar.Select(k => k with { Cevaplar = k.Cevaplar.Take(4).ToList(), Puanlar = [25, 25, 25, 25] }).ToList() }, Zaman);

        _s.AnahtarUyarilari().Should().Contain([
            "Optik dosyasındaki cevap alanı 5 soruluk; soru sayısı 4 girildi.",
            "A kitapçığı için seçilen 3. satırın kitapçık alanı 'B'.",
        ]);
    }

    [Fact]
    public void Anahtar_sifirlaninca_eslestirme_de_sifirlanir()
    {
        Hazirla();

        _s.CevapAnahtariniSifirla(Zaman);

        _s.CevapAnahtari.Should().BeNull();
        _s.TamamlananAdim.Should().Be(1);
        _s.EslestirmeBaslatildi.Should().BeFalse();
    }

    [Fact]
    public void Dosyalar_sifirlaninca_her_sey_temizlenir_anahtar_ayarlari_korunur()
    {
        Hazirla();

        _s.DosyalariSifirla(Zaman);

        _s.Dosyalar.Should().BeEmpty();
        _s.OptikKayitlari.Should().BeEmpty();
        _s.ListeOgrencileri.Should().BeEmpty();
        _s.TamamlananAdim.Should().Be(0);
        _s.CevapAnahtari!.Kitapciklar[0].KaynakSatirNo.Should().BeNull();
    }

    [Fact]
    public void Anahtar_satiri_optikte_olmali()
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"));
        ListeYukle(("233301014", "Ali Yılmaz"));

        FluentActions.Invoking(() => _s.CevapAnahtariniKaydet(Anahtar(kaynak: 99), Zaman))
            .Should().Throw<IsKuraliHatasi>().WithMessage("Optik dosyasında 99. satır yok.");
    }

    [Fact]
    public void Anahtar_numarali_satir_anahtar_olarak_secilmese_de_ogrenci_sayilmaz()
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"));
        ListeYukle(("233301014", "Ali Yılmaz"));
        _s.CevapAnahtariniKaydet(Anahtar(kaynak: null), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);

        _s.AnahtarSatirlari.Should().BeEmpty();
        _s.OgrenciOptikKayitlari.Select(k => k.OgrenciNo).Should().Equal("233301014");
        Optik("000000000").AnahtarSatiri.Should().BeTrue();
    }

    [Fact]
    public void Yalnizca_anahtar_satiri_olan_optikle_birinci_adim_tamamlanmaz()
    {
        _s.OptikYukle(Dosya(DosyaTuru.Optik), OptikFormatAyari.Varsayilan, 5,
            [new SinavOptikKaydi(_s.Id, 1, "000000000", false, "", "A", null, "ABCDE")], Zaman);
        ListeYukle(("233301014", "Ali Yılmaz"));

        _s.DosyalarTamam.Should().BeFalse();
    }

    [Fact]
    public void Okunamayan_haneli_numara_jokerle_tek_tutan_ogrenciye_onerilir_ad_onerisine_girmez()
    {
        OptikYukle(("233301014", "ALİ YILMAZ", "A"), ("2433120 5", "KEMAL ARSLAN", "A"));
        ListeYukle(("233301014", "Ali Yılmaz"), ("243312045", "Kemal Arslan"), ("253301016", "Elif Kara"));
        _s.CevapAnahtariniKaydet(Anahtar(), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);

        _s.Oneriler().Should().Equal(new EslesmeOnerisi(Optik("2433120 5").Id, Liste("243312045").Id, OneriTuru.OkunamayanHane));
    }
}
