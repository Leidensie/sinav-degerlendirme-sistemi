using FluentAssertions;
using Sds.Domain.Notlandirma;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Optik;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

/// <summary>Sihirbazın 5. adımı (GEREKSINIMLER §7.5): kitapçık eşleştirmesi, çıktılar, tamamlama ve düzenlemeye açma.</summary>
public class OgrenmeCiktilariAdimiTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Hoca = Guid.NewGuid();
    private readonly Sinav _s = new(Guid.NewGuid(), SinavTuru.Vize, SinavFormati.CoktanSecmeli, Hoca, Zaman);

    private SinavDosyasi Dosya(DosyaTuru tur) => new(_s.Id, tur, 1, "x", 3, Hoca, Zaman, [], []);

    private static CevapAnahtariGirdisi Anahtar(int kitapcik = 2, int soru = 4)
    {
        var harfler = "ABCD"[..kitapcik];
        return new CevapAnahtariGirdisi(100, soru, kitapcik, true, false, harfler
            .Select(h => new KitapcikGirdisi(h.ToString(), null, Enumerable.Repeat("A", soru).ToList(), Enumerable.Repeat(100m / soru, soru).ToList()))
            .ToList());
    }

    private void NotDuzenlemeyeKadar(int kitapcik = 2)
    {
        _s.OptikYukle(
            Dosya(DosyaTuru.Optik), OptikFormatAyari.Varsayilan, 4, [new SinavOptikKaydi(_s.Id, 1, "1001", false, "X", "A", "1", "AAAA")], Zaman);
        _s.SinifListesiEkle(Dosya(DosyaTuru.SinifListesi), [new SinavListeOgrencisi(_s.Id, 1, 2, "1001", "X")], Zaman);
        _s.CevapAnahtariniKaydet(Anahtar(kitapcik), Zaman);
        _s.CevapAnahtariniTamamla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);
        _s.NotDuzenlemeyiTamamla(Zaman);
    }

    private void Esle() => _s.KitapcikEslemesiniKaydet(new Dictionary<string, IReadOnlyList<int>> { ["B"] = [2, 1, 4, 3] }, Zaman);

    private static SinavCiktisiGirdisi Cikti(Guid id, string metin, params int[] sorular) => new(id, metin, sorular);

    [Fact]
    public void Coklu_kitapcikta_esleme_kaydedilmeden_cikti_girilemez()
    {
        NotDuzenlemeyeKadar();

        var once = () => _s.CiktilariKaydet([Cikti(Guid.NewGuid(), "ÖÇ", 1)], Zaman);
        once.Should().Throw<IsKuraliHatasi>().WithMessage("*kitapçık soru eşleştirmesini*");

        Esle();
        _s.KitapcikEslemesiTamam.Should().BeTrue();
        once.Should().NotThrow();
    }

    [Fact]
    public void Tek_kitapcikta_esleme_gerekmez()
    {
        NotDuzenlemeyeKadar(kitapcik: 1);

        _s.KitapcikEslemesiTamam.Should().BeTrue();
        var esle = () => _s.KitapcikEslemesiniKaydet(new Dictionary<string, IReadOnlyList<int>>(), Zaman);
        esle.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Eksik_esleme_kaydedilmez()
    {
        NotDuzenlemeyeKadar(kitapcik: 3);

        var eksik = () => _s.KitapcikEslemesiniKaydet(new Dictionary<string, IReadOnlyList<int>> { ["B"] = [2, 1, 4, 3] }, Zaman);
        eksik.Should().Throw<IsKuraliHatasi>().WithMessage("C kitapçığının*");
        _s.KitapcikEslemeleri.Should().BeEmpty();
    }

    [Fact]
    public void Not_duzenleme_bitmeden_bes_adim_acilmaz()
    {
        NotDuzenlemeyeKadar();
        _s.EkNotKalemiEkle("Proje", Domain.Puanlama.EkNotTuru.EkPuan, null, Hoca, Zaman);

        var esle = Esle;
        esle.Should().Throw<IsKuraliHatasi>().WithMessage("*not düzenleme*");
    }

    [Fact]
    public void Ciktilar_sirayla_kaydedilir_sorular_siralanir_ve_tekrar_temizlenir()
    {
        NotDuzenlemeyeKadar();
        Esle();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        _s.CiktilariKaydet([Cikti(b, "İkinci", 4, 2, 2), Cikti(a, "Birinci")], Zaman);

        _s.SiraliCiktilar.Select(c => (c.OgrenmeCiktisiId, c.Kod, c.Aciklama)).Should().Equal((b, "ÖÇ1", "İkinci"), (a, "ÖÇ2", "Birinci"));
        _s.SiraliCiktilar[0].Sorular.Should().Equal(2, 4);
        _s.CiktiUyarilari().Should().BeEquivalentTo("2 soru hiçbir çıktıya bağlı değil (1, 3).", "ÖÇ2'ye hiç soru bağlanmadı.");
    }

    [Fact]
    public void Ayni_cikti_iki_kez_ve_aralik_disi_soru_reddedilir()
    {
        NotDuzenlemeyeKadar();
        Esle();
        var id = Guid.NewGuid();

        var iki = () => _s.CiktilariKaydet([Cikti(id, "A"), Cikti(id, "B")], Zaman);
        iki.Should().Throw<IsKuraliHatasi>();
        var aralik = () => _s.CiktilariKaydet([Cikti(id, "A", 5)], Zaman);
        aralik.Should().Throw<IsKuraliHatasi>().WithMessage("*1 ile 4*");
    }

    [Fact]
    public void Cikti_yeniden_kaydedilince_ayni_kayit_guncellenir_cikarilan_silinir()
    {
        NotDuzenlemeyeKadar();
        Esle();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        _s.CiktilariKaydet([Cikti(a, "A", 1), Cikti(b, "B", 2)], Zaman);
        var kayitId = _s.SiraliCiktilar[0].Id;

        _s.CiktilariKaydet([Cikti(a, "A düzeltildi", 1, 3)], Zaman);

        _s.Ciktilar.Should().ContainSingle();
        _s.SiraliCiktilar[0].Id.Should().Be(kayitId);
        _s.SiraliCiktilar[0].Aciklama.Should().Be("A düzeltildi");
    }

    [Fact]
    public void Tamamlama_en_az_bir_cikti_ister_ve_kurallari_kopyalar()
    {
        NotDuzenlemeyeKadar();
        Esle();

        var bos = () => _s.Tamamla(AnalizKurallari.Varsayilan, HarfNotuSemasi.Varsayilan, Zaman);
        bos.Should().Throw<IsKuraliHatasi>().WithMessage("Analiz için en az bir öğrenme çıktısı eklemelisiniz.");

        _s.CiktilariKaydet([Cikti(Guid.NewGuid(), "A", 1)], Zaman);
        var sema = HarfNotuSemasi.Varsayilan with { Ad = "Özel", Surum = 3 };
        _s.Tamamla(new AnalizKurallari(65, 55), sema, Zaman.AddHours(1));

        _s.Durum.Should().Be(SinavDurumu.Tamamlandi);
        _s.HarfSemasi.Should().Be(sema, "harf şeması sınava snapshot olarak yazılır");
        _s.TamamlananAdim.Should().Be(5);
        _s.AnalizKurallari.Should().Be(new AnalizKurallari(65, 55));
        _s.TamamlanmaTarihi.Should().Be(Zaman.AddHours(1));
    }

    [Fact]
    public void Tamamlanan_sinavin_tarihi_duzenlenebilir_ve_sinav_tamamlanmis_kalir()
    {
        NotDuzenlemeyeKadar();
        Esle();
        _s.CiktilariKaydet([Cikti(Guid.NewGuid(), "A", 1)], Zaman);
        _s.Tamamla(AnalizKurallari.Varsayilan, HarfNotuSemasi.Varsayilan, Zaman);

        _s.SinavTarihiBelirle(new DateOnly(2026, 11, 14), Zaman.AddDays(1));

        _s.SinavTarihi.Should().Be(new DateOnly(2026, 11, 14));
        _s.Durum.Should().Be(SinavDurumu.Tamamlandi);
        _s.TamamlananAdim.Should().Be(5);
        _s.TamamlanmaTarihi.Should().Be(Zaman, "tarih bir hesap verisi değildir; sınav yeniden tamamlanmaz");
    }

    [Fact]
    public void Tamamlanan_sinav_kilitli_duzenlemeye_acilinca_verilerle_taslaga_doner()
    {
        NotDuzenlemeyeKadar();
        Esle();
        _s.CiktilariKaydet([Cikti(Guid.NewGuid(), "A", 1)], Zaman);
        _s.Tamamla(AnalizKurallari.Varsayilan, HarfNotuSemasi.Varsayilan, Zaman);

        var kilitli = () => _s.CiktilariKaydet([], Zaman);
        kilitli.Should().Throw<IsKuraliHatasi>().WithMessage("Tamamlanmış sınavda*");

        _s.DuzenlemeyeAc(Zaman);

        _s.Durum.Should().Be(SinavDurumu.Taslak);
        _s.TamamlananAdim.Should().Be(4);
        _s.Ciktilar.Should().ContainSingle();
        _s.KitapcikEslemesiTamam.Should().BeTrue();
        var tekrar = () => _s.DuzenlemeyeAc(Zaman);
        tekrar.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Soru_sayisi_degisince_esleme_ve_matris_silinir_ciktilar_kalir()
    {
        NotDuzenlemeyeKadar();
        Esle();
        _s.CiktilariKaydet([Cikti(Guid.NewGuid(), "A", 1, 2)], Zaman);

        _s.CevapAnahtariniKaydet(Anahtar(soru: 5), Zaman);

        _s.KitapcikEslemeleri.Should().BeEmpty();
        _s.Ciktilar.Should().ContainSingle().Which.Sorular.Should().BeEmpty();
    }

    [Fact]
    public void Kitapcik_sayisi_degisince_yalniz_esleme_silinir()
    {
        NotDuzenlemeyeKadar();
        Esle();
        _s.CiktilariKaydet([Cikti(Guid.NewGuid(), "A", 1, 2)], Zaman);

        _s.CevapAnahtariniKaydet(Anahtar(kitapcik: 3), Zaman);

        _s.KitapcikEslemeleri.Should().BeEmpty();
        _s.Ciktilar.Single().Sorular.Should().Equal(1, 2);
    }

    [Fact]
    public void Anahtarin_cevabi_duzeltilince_bes_adim_verileri_korunur()
    {
        NotDuzenlemeyeKadar();
        Esle();
        _s.CiktilariKaydet([Cikti(Guid.NewGuid(), "A", 1, 2)], Zaman);
        var anahtar = Anahtar();
        var duzeltilmis = anahtar with
        {
            Kitapciklar = [anahtar.Kitapciklar[0] with { Cevaplar = ["B", "A", "A", "A"] }, anahtar.Kitapciklar[1]],
        };

        _s.CevapAnahtariniKaydet(duzeltilmis, Zaman);

        _s.KitapcikEslemeleri.Should().ContainSingle();
        _s.Ciktilar.Single().Sorular.Should().Equal(1, 2);
    }

    [Fact]
    public void Puani_farkli_eslesen_sorular_uyari_verir()
    {
        _s.OptikYukle(
            Dosya(DosyaTuru.Optik), OptikFormatAyari.Varsayilan, 2, [new SinavOptikKaydi(_s.Id, 1, "1001", false, "X", "A", "1", "AA")], Zaman);
        _s.SinifListesiEkle(Dosya(DosyaTuru.SinifListesi), [new SinavListeOgrencisi(_s.Id, 1, 2, "1001", "X")], Zaman);
        _s.CevapAnahtariniKaydet(
            new CevapAnahtariGirdisi(100, 2, 2, false, false, [
                new KitapcikGirdisi("A", null, ["A", "B"], [40, 60]),
                new KitapcikGirdisi("B", null, ["B", "A"], [40, 60]),
            ]),
            Zaman);
        _s.CevapAnahtariniTamamla(Zaman);
        _s.EslestirmeyiTamamla(Zaman);
        _s.NotDuzenlemeyiTamamla(Zaman);

        _s.KitapcikEslemesiniKaydet(new Dictionary<string, IReadOnlyList<int>> { ["B"] = [2, 1] }, Zaman);

        _s.KitapcikEslemeUyarilari().Should().HaveCount(2).And.Contain(u => u.StartsWith("B kitapçığının 1. sorusu (40 puan) ile A kitapçığının 2. sorusunun (60 puan)"));
    }
}
