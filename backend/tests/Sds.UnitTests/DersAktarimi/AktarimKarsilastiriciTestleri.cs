using FluentAssertions;
using Sds.Application.DersAktarimi;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;

namespace Sds.UnitTests.DersAktarimi;

/// <summary>Bologna aktarımının karşılaştırması (GEREKSINIMLER-v2 §7): yeni / değişen / aynı / kaynakta yok; hiçbir şey silinmez.</summary>
public class AktarimKarsilastiriciTestleri
{
    private static readonly Guid Bolum = Guid.NewGuid();
    private static readonly Guid BaskaBolum = Guid.NewGuid();

    private static readonly Dictionary<Donem, AkademikDonemDurumu> IkiDonemAcik = new()
    {
        [Donem.Guz] = AkademikDonemDurumu.Acik,
        [Donem.Bahar] = AkademikDonemDurumu.Acik,
    };

    private static MevcutDurum Durum(
        IReadOnlyList<MevcutDers>? dersler = null, IReadOnlyList<MevcutCikti>? ciktilar = null, IReadOnlyList<MevcutKisi>? kisiler = null,
        Dictionary<Donem, AkademikDonemDurumu>? donemler = null) =>
        new(Bolum, "2026-2027", dersler ?? [], ciktilar ?? [], kisiler ?? [], donemler ?? IkiDonemAcik);

    private static DersVerisi Veri(
        IReadOnlyList<KaynakDers>? dersler = null, IReadOnlyList<KaynakCikti>? ciktilar = null, IReadOnlyList<KaynakPersonel>? personel = null,
        IReadOnlyList<KaynakAtama>? atamalar = null) =>
        new(dersler ?? [], ciktilar ?? [], personel ?? [], atamalar ?? [], []);

    private static KaynakDers Ders(string kod, string ad = "Ders", Donem donem = Donem.Guz, int? yariyil = 5, decimal? akts = 5) =>
        new(2, kod, ad, yariyil, donem, OgretimTuru.NormalOgretim, 3, akts);

    private static MevcutKisi Kisi(string eposta, Rol roller = Rol.OgretimElemani, Guid? bolum = null, string ad = "Ali Veli") =>
        new(Guid.NewGuid(), ad, eposta, "123", "Dr.", roller, bolum ?? Bolum, true);

    [Fact]
    public void Dersler_yeni_degisen_ayni_ve_kaynakta_olmayan_olarak_ayrilir_sinif_yariyildan()
    {
        var degisen = new MevcutDers(Guid.NewGuid(), "BIL303", "Eski Ad", Donem.Guz, 2, OgretimTuru.NormalOgretim, 3, 4, [], []);
        var ayni = new MevcutDers(Guid.NewGuid(), "BIL305", "Veritabanı", Donem.Guz, 3, OgretimTuru.NormalOgretim, 3, 5, [], []);
        var eski = new MevcutDers(Guid.NewGuid(), "BIL999", "Kaldırılan", Donem.Guz, 1, null, null, null, [], []);

        var k = AktarimKarsilastirici.Karsilastir(
            Veri([Ders("BIL301", "Veri Yapıları"), Ders("BIL303", "İşletim Sistemleri"), Ders("BIL305", "Veritabanı")]),
            Durum([degisen, ayni, eski]));

        k.Hatalar.Should().BeEmpty();
        k.Dersler.Select(d => (d.Kod, d.Durum)).Should().Equal(
            ("BIL301", DegisiklikDurumu.Yeni), ("BIL303", DegisiklikDurumu.Degisen), ("BIL305", DegisiklikDurumu.Ayni), ("BIL999", DegisiklikDurumu.KaynaktaYok));
        k.Dersler[0].Sinif.Should().Be(3, "5. yarıyıl 3. sınıftır");
        k.Dersler[1].Farklar.Should().Equal("Ad: Eski Ad → İşletim Sistemleri", "Sınıf: 2 → 3", "AKTS: 4 → 5");
        k.DegisiklikVar.Should().BeTrue();
    }

    [Fact]
    public void Donemi_acilmamis_ya_da_kapali_dersler_atlanir_ciktilari_yine_uygulanir()
    {
        var k = AktarimKarsilastirici.Karsilastir(
            Veri([Ders("BIL301"), Ders("BIL302", donem: Donem.Bahar)], [new(3, "BIL302", 1, "Yazılım süreçlerini açıklar")],
                atamalar: [new(2, "BIL302", "a@x.edu", AtamaRolu.OgretimElemani)]),
            Durum(kisiler: [Kisi("a@x.edu")], donemler: new() { [Donem.Guz] = AkademikDonemDurumu.Acik }));

        k.Dersler.Single(d => d.Kod == "BIL302").Durum.Should().Be(DegisiklikDurumu.Atlandi);
        k.Dersler.Single(d => d.Kod == "BIL302").Not.Should().Contain("Bahar dönemi henüz açılmamış");
        k.Uyarilar.Should().ContainSingle().Which.Should().Contain("Bahar");
        k.Ciktilar.Single().Durum.Should().Be(DegisiklikDurumu.Yeni);
        k.Atamalar.Single().Durum.Should().Be(DegisiklikDurumu.Atlandi);

        var kapali = AktarimKarsilastirici.Karsilastir(Veri([Ders("BIL301")]), Durum(donemler: new() { [Donem.Guz] = AkademikDonemDurumu.Kapali }));
        kapali.Dersler.Single().Not.Should().Contain("kapatılmış");
    }

    [Fact]
    public void Ciktilar_siradan_eslenir_metni_degisen_guncellenir_sirasiz_ayni_metin_kimligini_korur()
    {
        var birinci = new MevcutCikti(Guid.NewGuid(), "BIL301", 1, "Eski metin");
        var ikinci = new MevcutCikti(Guid.NewGuid(), "BIL301", 2, "Algoritma analiz eder");
        var elle = new MevcutCikti(Guid.NewGuid(), "BIL301", null, "Temel veri yapılarını açıklar");
        var fazla = new MevcutCikti(Guid.NewGuid(), "BIL301", null, "Kaynakta olmayan");

        var k = AktarimKarsilastirici.Karsilastir(
            Veri([Ders("BIL301")], [
                new(2, "BIL301", 1, "Yeni  metin "),
                new(3, "BIL301", 2, "Algoritma analiz eder"),
                new(4, "BIL301", 3, "Temel veri yapılarını açıklar"),
                new(5, "BIL301", 4, "Graf algoritmalarını uygular"),
            ]),
            Durum(ciktilar: [birinci, ikinci, elle, fazla]));

        k.Ciktilar.Select(c => (c.Sira, c.Durum, c.MevcutId)).Should().Equal(
            (1, DegisiklikDurumu.Degisen, birinci.Id),
            (2, DegisiklikDurumu.Ayni, ikinci.Id),
            (3, DegisiklikDurumu.Degisen, elle.Id),
            (4, DegisiklikDurumu.Yeni, null),
            (null, DegisiklikDurumu.KaynaktaYok, fazla.Id));
        k.Ciktilar[0].Metin.Should().Be("Yeni metin");
        k.Ciktilar[0].EskiMetin.Should().Be("Eski metin");
    }

    [Fact]
    public void Kaynakta_olmayan_dersin_ciktisi_hatadir()
    {
        var k = AktarimKarsilastirici.Karsilastir(Veri([Ders("BIL301")], [new(7, "MAT101", 1, "Türev alır")]), Durum());

        k.Hatalar.Should().ContainSingle().Which.Should().Be(new AktarimHatasi("ÖğrenmeÇıktıları", 7, "MAT101 kodlu ders \"Dersler\" sayfasında yok."));
    }

    [Fact]
    public void Personel_yeni_degisen_ve_baska_bolumdeki_kisi_ayrilir_rol_alinmaz()
    {
        var mevcut = Kisi("ayse@x.edu", Rol.Yardimci, ad: "Ayşe Kaya");
        var baska = Kisi("mehmet@x.edu", bolum: BaskaBolum);
        var kaynakta = Kisi("zeynep@x.edu", ad: "Zeynep Ak");
        var kaynaktaYok = Kisi("eski@x.edu", ad: "Eski Hoca");

        var k = AktarimKarsilastirici.Karsilastir(
            Veri([Ders("BIL301")], personel: [
                new(2, "Can Yılmaz", "can@x.edu", "555", "Arş. Gör.", false, true),
                new(3, "Ayşe Kaya", "ayse@x.edu", "123", "Dr.", true, false),
                new(4, "Mehmet Öz", "mehmet@x.edu", "9", null, true, false),
                new(5, "Zeynep Ak", "zeynep@x.edu", "123", "Dr.", true, false),
            ]),
            Durum(kisiler: [mevcut, baska, kaynakta, kaynaktaYok]));

        k.Personel.Select(p => (p.Eposta, p.Durum)).Should().Equal(
            ("can@x.edu", DegisiklikDurumu.Yeni), ("ayse@x.edu", DegisiklikDurumu.Degisen), ("zeynep@x.edu", DegisiklikDurumu.Ayni),
            ("eski@x.edu", DegisiklikDurumu.KaynaktaYok));
        var ayse = k.Personel[1];
        ayse.Farklar.Should().Equal("Öğretim Elemanı rolü eklenecek");
        (ayse.OgretimElemani, ayse.Yardimci).Should().Be((true, true), "var olan rol alınmaz");
        k.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain("mehmet@x.edu başka bir bölüme");
    }

    [Fact]
    public void Atamalar_rol_ve_kisi_denetlenir_mevcut_atama_ayni_kaynakta_olmayan_bilgi_olur()
    {
        var hoca = Kisi("hoca@x.edu");
        var yardimci = Kisi("y@x.edu", Rol.Yardimci);
        var eskiHoca = Kisi("eski@x.edu");
        var ders = new MevcutDers(Guid.NewGuid(), "BIL301", "Ders", Donem.Guz, 3, OgretimTuru.NormalOgretim, 3, 5, ["hoca@x.edu", "eski@x.edu"], []);

        var k = AktarimKarsilastirici.Karsilastir(
            Veri([Ders("BIL301", "Ders"), Ders("BIL303")], personel: [new(2, "Yeni Kişi", "yeni@x.edu", "1", null, true, false)], atamalar: [
                new(2, "BIL301", "hoca@x.edu", AtamaRolu.OgretimElemani),
                new(3, "BIL301", "y@x.edu", AtamaRolu.Yardimci),
                new(4, "BIL303", "yeni@x.edu", AtamaRolu.OgretimElemani),
                new(5, "BIL303", "y@x.edu", AtamaRolu.OgretimElemani),   // yardımcının öğretim elemanı rolü yok
                new(6, "BIL303", "kimse@x.edu", AtamaRolu.Yardimci),     // hiçbir yerde yok
                new(7, "MAT101", "hoca@x.edu", AtamaRolu.OgretimElemani), // ders yok
            ]),
            Durum([ders], kisiler: [hoca, yardimci, eskiHoca]));

        k.Atamalar.Select(a => (a.DersKodu, a.Eposta, a.Durum)).Should().Equal(
            ("BIL301", "hoca@x.edu", DegisiklikDurumu.Ayni),
            ("BIL301", "y@x.edu", DegisiklikDurumu.Yeni),
            ("BIL303", "yeni@x.edu", DegisiklikDurumu.Yeni),
            ("BIL301", "eski@x.edu", DegisiklikDurumu.KaynaktaYok));
        k.Hatalar.Select(h => h.Satir).Should().Equal(5, 6, 7);
        k.Hatalar[0].Mesaj.Should().Contain("Öğretim Elemanı rolü yok");
    }

    [Fact]
    public void Ayni_derste_hem_egitmen_hem_yardimci_olunamaz()
    {
        var kisi = Kisi("a@x.edu", Rol.OgretimElemani | Rol.Yardimci);
        var ders = new MevcutDers(Guid.NewGuid(), "BIL301", "Ders", Donem.Guz, 3, OgretimTuru.NormalOgretim, 3, 5, ["a@x.edu"], []);

        var k = AktarimKarsilastirici.Karsilastir(
            Veri([Ders("BIL301", "Ders")], atamalar: [new(2, "BIL301", "a@x.edu", AtamaRolu.Yardimci)]), Durum([ders], kisiler: [kisi]));

        k.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain("zaten öğretim elemanı");
    }

    [Fact]
    public void Her_sey_ayniysa_uygulanacak_degisiklik_yoktur()
    {
        var hoca = Kisi("hoca@x.edu", ad: "Ali Veli");
        var ders = new MevcutDers(Guid.NewGuid(), "BIL301", "Ders", Donem.Guz, 3, OgretimTuru.NormalOgretim, 3, 5, ["hoca@x.edu"], []);

        var k = AktarimKarsilastirici.Karsilastir(
            Veri([Ders("BIL301", "Ders")], [new(2, "BIL301", 1, "Çıktı")], [new(2, "Ali Veli", "hoca@x.edu", "123", "Dr.", true, false)],
                [new(2, "BIL301", "hoca@x.edu", AtamaRolu.OgretimElemani)]),
            Durum([ders], [new MevcutCikti(Guid.NewGuid(), "BIL301", 1, "Çıktı")], [hoca]));

        k.Hatalar.Should().BeEmpty();
        k.DegisiklikVar.Should().BeFalse();
    }
}
