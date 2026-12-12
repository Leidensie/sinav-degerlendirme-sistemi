using Sds.Domain.Notlandirma;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Puanlama;

namespace Sds.Domain.Sinavlar;

/// <summary>
/// Sihirbazın 5. adımı: kitapçık soru eşleştirmesi, öğrenme çıktıları ve çıktı–soru matrisi (GEREKSINIMLER §7.5, §7.6); sınavın
/// tamamlanması ve analiz. Matris A kitapçığı soru numarasıyla tutulur. Soru sayısı değişirse kitapçık eşlemesi ve matris silinir
/// (çıktılar korunur); kitapçık sayısı değişirse yalnızca eşleme silinir.
/// <para>
/// Tamamlanan sınavın sihirbaz adımları kilitlidir; "Düzenlemeye Aç" (<see cref="DuzenlemeyeAc"/>) sınavı verileriyle birlikte
/// taslağa döndürür, yeniden tamamlanana kadar analiz kapalıdır.
/// </para>
/// </summary>
public partial class Sinav
{
    public const int CiktiEnFazla = 30;

    private readonly List<KitapcikSoruEslemesi> _kitapcikEslemeleri = [];
    private readonly List<SinavCiktisi> _ciktilar = [];

    /// <summary>Sınav tamamlanırken kullanılan eşiklerin kopyası (snapshot).</summary>
    public AnalizKurallari? AnalizKurallari { get; private set; }

    /// <summary>Sınav tamamlanırken kullanılan harf notu şemasının kopyası (snapshot); taslakta boş (güncel şema kullanılır).</summary>
    public HarfNotuSemasi? HarfSemasi { get; private set; }

    public DateTimeOffset? TamamlanmaTarihi { get; private set; }

    public IReadOnlyCollection<KitapcikSoruEslemesi> KitapcikEslemeleri => _kitapcikEslemeleri;

    public IReadOnlyCollection<SinavCiktisi> Ciktilar => _ciktilar;

    public IReadOnlyList<SinavCiktisi> SiraliCiktilar => _ciktilar.OrderBy(c => c.Sira).ToList();

    public bool KitapcikEslemesiGerekli => KitapcikSayisi > 1;

    /// <summary>Tek kitapçıkta her zaman; birden fazla kitapçıkta A dışındaki her kitapçığın eşlemesi kaydedildiyse.</summary>
    public bool KitapcikEslemesiTamam =>
        SoruSayisi is { } n
        && Kitapciklar.Harfler(KitapcikSayisi).Skip(1).All(h => _kitapcikEslemeleri.Any(e => e.Kitapcik == h && e.ASorulari.Count == n));

    /// <summary>Kitapçığın A eşlemesi; A kitapçığında <c>null</c> (numaralar aynı).</summary>
    public IReadOnlyList<int>? ASorulari(string kitapcik) =>
        kitapcik == "A" ? null : _kitapcikEslemeleri.SingleOrDefault(e => e.Kitapcik == kitapcik)?.ASorulari;

    /// <summary>Kitapçığın şık eşlemeleri (§8b); A kitapçığında ya da girilmemişse <c>null</c>.</summary>
    public IReadOnlyList<string?>? SikEslemeleri(string kitapcik) =>
        kitapcik == "A" ? null : _kitapcikEslemeleri.SingleOrDefault(e => e.Kitapcik == kitapcik)?.SikEslemeleri;

    /// <summary>
    /// B (C, D) kitapçıklarının A eşlemesini kaydeder; hepsi eksiksiz olmalıdır. Şık eşlemeleri (§8b) isteğe bağlıdır; verilmeyen kitapçığınki silinir.
    /// </summary>
    public void KitapcikEslemesiniKaydet(
        IReadOnlyDictionary<string, IReadOnlyList<int>> eslemeler,
        DateTimeOffset zaman,
        IReadOnlyDictionary<string, IReadOnlyList<string?>>? sikEslemeleri = null)
    {
        CiktiAdimiOlmali();
        if (!KitapcikEslemesiGerekli)
        {
            throw new IsKuraliHatasi("Sınav tek kitapçıklı; kitapçık soru eşleştirmesi gerekmez.");
        }

        var harfler = Kitapciklar.Harfler(KitapcikSayisi).Skip(1).ToList();
        var fazla = eslemeler.Keys.Except(harfler).ToList();
        if (fazla.Count > 0)
        {
            throw new IsKuraliHatasi($"Sınavda {string.Join(", ", fazla)} kitapçığı yok.");
        }

        var temiz = harfler.ToDictionary(h => h, h => KitapcikEslemeKurali.Denetle(h, eslemeler.GetValueOrDefault(h), SoruSayisi!.Value));
        var siklar = harfler.ToDictionary(h => h, h => sikEslemeleri?.GetValueOrDefault(h) is { } l
            ? SikEslemeKurali.Denetle(h, l, SoruSayisi!.Value) is var d && d.Any(x => x is not null) ? d : null
            : null);
        foreach (var (harf, aSorulari) in temiz)
        {
            var mevcut = _kitapcikEslemeleri.SingleOrDefault(e => e.Kitapcik == harf);
            if (mevcut is null)
            {
                _kitapcikEslemeleri.Add(new KitapcikSoruEslemesi(Id, harf, aSorulari, siklar[harf]));
            }
            else
            {
                mevcut.Guncelle(aSorulari, siklar[harf]);
            }
        }

        Guncellendi(zaman);
    }

    public void KitapcikEslemesiniSifirla(DateTimeOffset zaman)
    {
        CiktiAdimiOlmali();
        _kitapcikEslemeleri.Clear();
        Guncellendi(zaman);
    }

    /// <summary>Eşlenen sorular arasında puanı farklı olanlar (kaydı engellemez).</summary>
    public IReadOnlyList<string> KitapcikEslemeUyarilari()
    {
        var uyarilar = new List<string>();
        var a = _anahtarlar.SingleOrDefault(k => k.Kitapcik == "A");
        if (a is null)
        {
            return uyarilar;
        }

        foreach (var e in _kitapcikEslemeleri.OrderBy(e => e.Kitapcik))
        {
            var anahtar = _anahtarlar.SingleOrDefault(k => k.Kitapcik == e.Kitapcik);
            if (anahtar is null)
            {
                continue;
            }

            foreach (var (j, s) in KitapcikEslemeKurali.PuanFarklari(a.Sorular, anahtar.Sorular, e.ASorulari))
            {
                uyarilar.Add(
                    $"{e.Kitapcik} kitapçığının {j}. sorusu ({anahtar.Sorular[j - 1].Puan:0.##} puan) ile A kitapçığının {s}. sorusunun " +
                    $"({a.Sorular[s - 1].Puan:0.##} puan) puanı farklı. Çıktı başarısında her öğrencinin kendi kitapçığındaki puan kullanılır.");
            }
        }

        return uyarilar;
    }

    /// <summary>
    /// Çıktıları ve matrisi kaydeder (taslak; eksik olabilir). Liste sırası çıktı sırasıdır. Katalog kimliği her sınavda bir kez
    /// kullanılabilir; metin bu sınavın snapshot'ı olarak yazılır.
    /// </summary>
    public void CiktilariKaydet(IReadOnlyList<SinavCiktisiGirdisi> girdiler, DateTimeOffset zaman)
    {
        CiktiAdimiOlmali();
        if (!KitapcikEslemesiTamam)
        {
            throw new IsKuraliHatasi("Önce kitapçık soru eşleştirmesini kaydedin.");
        }

        if (girdiler.Count > CiktiEnFazla)
        {
            throw new IsKuraliHatasi($"Bir sınavda en fazla {CiktiEnFazla} öğrenme çıktısı olabilir.");
        }

        if (girdiler.GroupBy(g => g.OgrenmeCiktisiId).Any(g => g.Count() > 1))
        {
            throw new IsKuraliHatasi("Aynı öğrenme çıktısı sınava birden fazla kez eklenemez.");
        }

        var n = SoruSayisi!.Value;
        var temiz = girdiler.Select((g, i) =>
        {
            var aciklama = CiktiMetni.Denetle(g.Aciklama);
            var sorular = (g.Sorular ?? []).Distinct().Order().ToList();
            if (sorular.Any(s => s < 1 || s > n))
            {
                throw new IsKuraliHatasi($"ÖÇ{i + 1}: soru numaraları 1 ile {n} arasında olmalıdır.");
            }

            return (g.OgrenmeCiktisiId, Sira: i + 1, aciklama, sorular);
        }).ToList();

        _ciktilar.RemoveAll(c => temiz.All(t => t.OgrenmeCiktisiId != c.OgrenmeCiktisiId));
        foreach (var (id, sira, aciklama, sorular) in temiz)
        {
            var cikti = _ciktilar.SingleOrDefault(c => c.OgrenmeCiktisiId == id);
            if (cikti is null)
            {
                cikti = new SinavCiktisi(Id, id);
                _ciktilar.Add(cikti);
            }

            cikti.Guncelle(sira, aciklama, sorular);
        }

        Guncellendi(zaman);
    }

    /// <summary>Kaydetmeyi engellemeyen uyarılar: hiçbir çıktıya bağlı olmayan sorular, sorusu olmayan çıktılar.</summary>
    public IReadOnlyList<string> CiktiUyarilari()
    {
        var uyarilar = new List<string>();
        if (SoruSayisi is not { } n || _ciktilar.Count == 0)
        {
            return uyarilar;
        }

        var bagli = _ciktilar.SelectMany(c => c.Sorular).ToHashSet();
        var bagsiz = Enumerable.Range(1, n).Where(s => !bagli.Contains(s)).ToList();
        if (bagsiz.Count > 0)
        {
            uyarilar.Add($"{bagsiz.Count} soru hiçbir çıktıya bağlı değil ({string.Join(", ", bagsiz)}).");
        }

        uyarilar.AddRange(SiraliCiktilar.Where(c => c.Sorular.Count == 0).Select(c => $"{c.Kod}{TurkceMetin.YonelmeEki(c.Sira)} hiç soru bağlanmadı."));
        return uyarilar;
    }

    /// <summary>"Kaydet ve Analizi Gör"ü engelleyen eksikler.</summary>
    public IReadOnlyList<string> TamamlanmaHatalari()
    {
        var hatalar = new List<string>();
        if (!NotDuzenlemeTamam)
        {
            hatalar.Add("Önce not düzenleme adımını tamamlayın.");
            return hatalar;
        }

        if (!KitapcikEslemesiTamam)
        {
            hatalar.Add("Kitapçık soru eşleştirmesini kaydedin.");
        }

        if (_ciktilar.Count == 0)
        {
            hatalar.Add("Analiz için en az bir öğrenme çıktısı eklemelisiniz.");
        }

        return hatalar;
    }

    /// <summary>"Kaydet ve Analizi Gör": sınav tamamlanır, analiz eşikleri ve harf notu şeması sınava kopyalanır.</summary>
    public void Tamamla(AnalizKurallari kurallar, HarfNotuSemasi harfSemasi, DateTimeOffset zaman)
    {
        TaslakOlmali();
        var hatalar = TamamlanmaHatalari();
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar));
        }

        var kuralHatalari = kurallar.Dogrula().Concat(harfSemasi.Dogrula()).ToList();
        if (kuralHatalari.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", kuralHatalari));
        }

        Durum = SinavDurumu.Tamamlandi;
        AnalizKurallari = kurallar;
        HarfSemasi = harfSemasi;
        TamamlanmaTarihi = zaman;
        Guncellendi(zaman);
    }

    /// <summary>Tamamlanmış sınavı verileriyle birlikte taslağa döndürür (sihirbaz 5. adımda açılır).</summary>
    public void DuzenlemeyeAc(DateTimeOffset zaman)
    {
        if (Durum != SinavDurumu.Tamamlandi)
        {
            throw new IsKuraliHatasi("Sınav zaten düzenlenebilir durumda.");
        }

        Durum = SinavDurumu.Taslak;
        Guncellendi(zaman);
    }

    /// <summary>
    /// Sınav analizi (GEREKSINIMLER §9.1, §7.6). Kartlar, başarı oranı ve puan dağılımı sınava girenlerin (elle puan girilenler dahil)
    /// düzeltilmiş puanından; soru, şık ve çıktı analizi optik cevabı olan öğrencilerden, A numarasına göre hesaplanır.
    /// </summary>
    public SinavAnalizi Analiz(AnalizKurallari kurallar)
    {
        CoktanSecmeliOlmali();
        if (!NotDuzenlemeTamam || !KitapcikEslemesiTamam)
        {
            throw new IsKuraliHatasi("Analiz için sınav girişini tamamlayın.");
        }

        var tablo = NotTablosu();
        var girenler = tablo.Where(s => s.Girdi).ToList();
        var puanlar = girenler.Select(s => s.DuzeltilmisPuan).ToList();
        var ciktilar = SiraliCiktilar;
        var aAnahtari = _anahtarlar.Single(a => a.Kitapcik == "A").Sorular;

        var ogrenciler = girenler.Select(s =>
        {
            var o = s.Ogrenci;
            var cevaplar = o.Durum == OgrenciDurumu.Girdi && o.Cevaplar is not null && o.Kitapcik is not null
                ? KitapcikEslemeKurali.ANumarasina(
                    o.Cevaplar, _anahtarlar.Single(a => a.Kitapcik == o.Kitapcik).Sorular, ASorulari(o.Kitapcik), SikEslemeleri(o.Kitapcik))
                : null;
            var basarilar = ciktilar.ToDictionary(
                c => c.Id,
                c => cevaplar is null ? null : CiktiBasariKurali.OgrenciBasarisi(cevaplar.Select(x => x.SoruPuani), c.Sorular.ToHashSet()));
            return new OgrenciAnalizi(s, cevaplar, basarilar);
        }).ToList();

        var optikli = ogrenciler.Where(o => o.Cevaplar is not null).ToList();
        var ciktiAnalizleri = ciktilar.Select(c => new CiktiAnalizi(
                c,
                c.Sorular.Sum(s => aAnahtari[s - 1].Puan),
                CiktiBasariKurali.Sinif(optikli.Select(o => o.CiktiBasarilari[c.Id]), kurallar.CiktiEsigi)))
            .ToList();

        return new SinavAnalizi(
            kurallar,
            OzetIstatistik.Hesapla(tablo.Count, puanlar),
            SinavAnalizKurali.BasariOrani(puanlar, kurallar.GecmeEsigi),
            puanlar.Count(p => p >= kurallar.GecmeEsigi),
            SinavAnalizKurali.PuanDagilimi(puanlar, MaksPuan),
            optikli.Count,
            ogrenciler.Count - optikli.Count,
            SinavAnalizKurali.Sorular(aAnahtari.Select(s => s.Puan).ToList(), optikli.Select(o => (o.Satir.Ogrenci.Kitapcik!, o.Cevaplar!)).ToList()),
            ciktiAnalizleri,
            ogrenciler);
    }

    /// <summary>Cevap anahtarının yapısı değişince 5. adımın ona bağlı verileri temizlenir.</summary>
    private void AnahtarYapisiDegisti(int? eskiSoruSayisi, int eskiKitapcikSayisi)
    {
        if (eskiSoruSayisi != SoruSayisi)
        {
            _kitapcikEslemeleri.Clear();
            _ciktilar.ForEach(c => c.SorulariTemizle());
        }
        else if (eskiKitapcikSayisi != KitapcikSayisi)
        {
            _kitapcikEslemeleri.Clear();
        }
    }

    private void CiktiAdimiOlmali()
    {
        TaslakOlmali();
        if (!NotDuzenlemeTamam)
        {
            throw new IsKuraliHatasi("Önce not düzenleme adımını tamamlayın.");
        }
    }
}

/// <param name="Cevaplar">A numarasına çevrilmiş cevaplar; optik cevabı olmayan (elle puan girilen) öğrencide boş.</param>
/// <param name="CiktiBasarilari">Sınav çıktısı kimliği (<see cref="SinavCiktisi.Id"/>) → öğrenci çıktı başarısı (%).</param>
public record OgrenciAnalizi(NotSatiri Satir, IReadOnlyList<CevapAyrintisi>? Cevaplar, IReadOnlyDictionary<Guid, decimal?> CiktiBasarilari);

/// <param name="ToplamPuan">Bağlı soruların A kitapçığındaki puan toplamı.</param>
public record CiktiAnalizi(SinavCiktisi Cikti, decimal ToplamPuan, CiktiBasarisi Basari);

/// <param name="SoruAnaliziOgrenciSayisi">Soru, şık ve çıktı analizine katılan (optik cevabı olan) öğrenci sayısı.</param>
/// <param name="OptiksizGirenSayisi">Sınava girmiş sayılan ama optik cevabı olmayan (elle puan girilen) öğrenci sayısı.</param>
public record SinavAnalizi(
    AnalizKurallari Kurallar,
    OzetIstatistik Ozet,
    decimal? BasariOrani,
    int BasariliSayisi,
    IReadOnlyList<int> PuanDagilimi,
    int SoruAnaliziOgrenciSayisi,
    int OptiksizGirenSayisi,
    IReadOnlyList<SoruAnalizi> Sorular,
    IReadOnlyList<CiktiAnalizi> Ciktilar,
    IReadOnlyList<OgrenciAnalizi> Ogrenciler);
