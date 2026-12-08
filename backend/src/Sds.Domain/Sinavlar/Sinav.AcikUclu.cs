using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Puanlama;

namespace Sds.Domain.Sinavlar;

/// <summary>
/// Açık uçlu sınav sihirbazı (GEREKSINIMLER §8). Çoktan seçmeliyle aynı adım durumlarını kullanır:
/// <list type="number">
/// <item>Sınıf Listesi: <see cref="SinifListesiEkle"/> (listede puan sütunları varsa servis <see cref="PuanlariYaz"/> ile yazar).</item>
/// <item>Soru Sayısı: <see cref="SoruYapisiniKaydet"/>. Soru tam puanları p(s), tek kitapçıklı (A) anahtar yapısında cevapsız saklanır;
/// böylece öğrenme çıktısı matrisi ve çıktı puan toplamları çoktan seçmeliyle aynı kodu kullanır (adım 2 = <see cref="AnahtarTamam"/>).</item>
/// <item>Not Yükleme: puanlar öğrenci numarasına bağlı taslak kayıtlardır (<see cref="SinavPuanKaydi"/>); <see cref="PuanlariTamamla"/>
/// sınav öğrencilerini soru puanlarıyla oluşturur (adım 3 = <see cref="EslestirmeTamam"/>).</item>
/// <item>Not Düzenleme ve 5. Öğrenme Çıktıları: ortak (kitapçık eşleştirmesi yok).</item>
/// </list>
/// </summary>
public partial class Sinav
{
    private readonly List<SinavPuanKaydi> _puanKayitlari = [];

    public IReadOnlyCollection<SinavPuanKaydi> PuanKayitlari => _puanKayitlari;

    public bool AcikUclu => Format == SinavFormati.AcikUclu;

    /// <summary>Soru tam puanları p(s) (A kitapçığı anahtarındaki puanlar); yapı girilmediyse boş.</summary>
    public IReadOnlyList<decimal> SoruTamPuanlari =>
        _anahtarlar.SingleOrDefault(a => a.Kitapcik == "A")?.Sorular.Select(s => s.Puan).ToList() ?? [];

    /// <summary>Puan kayıtlarındaki soru sütunu sayısı (en çok); 2. adımda soru sayısı olarak önerilir.</summary>
    public int? OnerilenAcikSoruSayisi =>
        _puanKayitlari.Where(k => k.Puan.SoruBazli).Select(k => k.SoruPuanlari!.Count).DefaultIfEmpty(0).Max() is var n and > 0 ? n : null;

    // ---- Adım 2: soru sayısı ----

    /// <summary>
    /// Soru sayısı ve maksimum puanı kaydeder ve adımı tamamlar. Dinamikse tam puanlar eşit dağıtılır, değilse her sorunun tam puanı
    /// verilir (toplamı maksimum puana eşit, her biri 0'dan büyük). Yapı değişirse 3. adımın onayı düşer (puanlar korunur);
    /// soru sayısı değişirse çıktı–soru matrisi temizlenir.
    /// </summary>
    public void SoruYapisiniKaydet(int soruSayisi, decimal maksPuan, bool dinamikPuan, IReadOnlyList<decimal>? soruPuanlari, DateTimeOffset zaman)
    {
        AcikUcluOlmali();
        TaslakOlmali();
        DosyalarOlmali();
        var g = CevapAnahtariKurali.YapiyiDenetle(new CevapAnahtariGirdisi(
            maksPuan, soruSayisi, 1, dinamikPuan, false,
            [new KitapcikGirdisi("A", null, Enumerable.Repeat(string.Empty, Math.Max(soruSayisi, 0)).ToList(), soruPuanlari ?? [])]));
        var puanlar = g.Kitapciklar[0].Puanlar;
        if (!dinamikPuan)
        {
            if (puanlar.Any(p => p <= 0))
            {
                throw new IsKuraliHatasi("Her sorunun tam puanı 0'dan büyük olmalıdır.");
            }

            if (puanlar.Sum() != maksPuan)
            {
                throw new IsKuraliHatasi(string.Create(
                    System.Globalization.CultureInfo.GetCultureInfo("tr-TR"),
                    $"Soru tam puanlarının toplamı {puanlar.Sum():0.##}; maksimum puana ({maksPuan:0.##}) eşit olmalıdır."));
            }
        }

        if (AnahtarOnaylandi && CevapAnahtari is { } eski && AyniAnahtar(eski, g))
        {
            return;
        }

        var (eskiSoru, eskiKitapcik) = (SoruSayisi, KitapcikSayisi);
        MaksPuan = g.MaksPuan;
        SoruSayisi = g.SoruSayisi;
        KitapcikSayisi = 1;
        DinamikPuan = g.DinamikPuan;
        CokluDogru = false;
        _anahtarlar.RemoveAll(a => a.Kitapcik != "A");
        var anahtar = _anahtarlar.FirstOrDefault(a => a.Kitapcik == "A");
        if (anahtar is null)
        {
            anahtar = new KitapcikAnahtari(Id, "A");
            _anahtarlar.Add(anahtar);
        }

        anahtar.Guncelle(g.Kitapciklar[0]);
        AnahtarYapisiDegisti(eskiSoru, eskiKitapcik);
        AnahtarOnaylandi = true;
        PuanlarDegisti();
        Guncellendi(zaman);
    }

    // ---- Adım 3: not yükleme ----

    /// <summary>
    /// Puanları yazar: puanı olan öğrencinin kaydı oluşur ya da değişir, puanı boş olanınki silinir (girmedi). Numaralar sınıf listesinde
    /// olmalıdır (listede olmayanları çağıran ayıklar ve raporlar). Doğrulama adım gösterilirken/tamamlanırken yapılır.
    /// </summary>
    public void PuanlariYaz(IReadOnlyCollection<PuanGirdisi> girdiler, PuanKaynagi kaynak, Guid kullaniciId, DateTimeOffset zaman)
    {
        AcikUcluOlmali();
        TaslakOlmali();
        DosyalarOlmali();
        var listede = EtkinListe.Select(o => o.OgrenciNo).ToHashSet();
        if (girdiler.FirstOrDefault(g => !listede.Contains(g.OgrenciNo)) is { } yok)
        {
            throw new IsKuraliHatasi($"{yok.OgrenciNo} numaralı öğrenci sınıf listesinde yok.");
        }

        foreach (var g in girdiler)
        {
            var kayit = _puanKayitlari.FirstOrDefault(k => k.OgrenciNo == g.OgrenciNo);
            if (!g.Puan.Girdi)
            {
                if (kayit is not null)
                {
                    _puanKayitlari.Remove(kayit);
                }

                continue;
            }

            if (kayit is null)
            {
                kayit = new SinavPuanKaydi(Id, g.OgrenciNo);
                _puanKayitlari.Add(kayit);
            }

            kayit.Yaz(g.Puan, kaynak, g.SatirNo, kullaniciId, zaman);
        }

        PuanlarDegisti();
        Guncellendi(zaman);
    }

    /// <summary>3. adım tablosu: sınıf listesindeki her öğrenci, puanı, hataları ve uyarıları (liste sırasıyla).</summary>
    public IReadOnlyList<NotYuklemeSatiri> NotYuklemeTablosu()
    {
        var kayitlar = _puanKayitlari.ToDictionary(k => k.OgrenciNo);
        var tamPuanlar = SoruTamPuanlari;
        return EtkinListe.Select(o =>
        {
            if (!kayitlar.TryGetValue(o.OgrenciNo, out var k))
            {
                return new NotYuklemeSatiri(o, null, null, [], []);
            }

            string Konum(string m) => k.SatirNo is { } s ? $"Satır {s}: {m}" : m;
            var hatalar = AnahtarTamam ? AcikUcluPuanKurali.Hatalar(k.Puan, tamPuanlar, MaksPuan).Select(Konum).ToList() : [];
            var uyarilar = AcikUcluPuanKurali.UyusmazlikUyarisi(k.Puan) is { } u ? [Konum(u)] : new List<string>();
            return new NotYuklemeSatiri(o, k, PuanYuvarlama.TamSayiya(k.Puan.Toplam!.Value), hatalar, uyarilar);
        }).ToList();
    }

    /// <summary>3. adımın "İleri"sini engelleyen eksikler.</summary>
    public IReadOnlyList<string> NotYuklemeHatalari()
    {
        if (!AnahtarTamam)
        {
            return ["Önce soru sayısı adımını tamamlayın."];
        }

        var tablo = NotYuklemeTablosu();
        var hatalar = tablo.SelectMany(s => s.Hatalar.Select(h => $"{s.Ogrenci.OgrenciNo} {s.Ogrenci.AdSoyad}: {h}")).ToList();
        if (tablo.All(s => !s.Girdi))
        {
            hatalar.Add("Hiçbir öğrencinin puanı girilmedi. Puan dosyası yükleyin ya da tabloya puan girin.");
        }

        return hatalar;
    }

    /// <summary>
    /// 3. adımın "İleri"si: sınav öğrencileri oluşur. Puanı olan girdi (ham puan tam sayıya yuvarlanır, soru puanları saklanır),
    /// olmayan girmedi (<see cref="SinavOgrencisi.GirmediPuani"/>). Not düzenleme verileri numaraya bağlı olduğu için korunur.
    /// </summary>
    public void PuanlariTamamla(DateTimeOffset zaman)
    {
        AcikUcluOlmali();
        TaslakOlmali();
        var hatalar = NotYuklemeHatalari();
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar.Take(5)) + (hatalar.Count > 5 ? $" (toplam {hatalar.Count} hata)" : string.Empty));
        }

        _ogrenciler.Clear();
        foreach (var s in NotYuklemeTablosu())
        {
            var puan = s.Kayit?.Puan;
            _ogrenciler.Add(SinavOgrencisi.AcikUclu(
                Id,
                s.Ogrenci.OgrenciNo,
                s.Ogrenci.AdSoyad,
                s.HamPuan,
                puan is { SoruBazli: true } ? puan.SoruPuanlari!.Select(p => p ?? 0).ToList() : null));
        }

        EslestirmeBaslatildi = true;
        EslestirmeOnaylandi = true;
        NotDuzenlemeOnaylandi = false;
        Guncellendi(zaman);
    }

    /// <summary>3. adımın "Sıfırla"sı: tüm puan kayıtları silinir.</summary>
    public void PuanlariSifirla(DateTimeOffset zaman)
    {
        AcikUcluOlmali();
        TaslakOlmali();
        _puanKayitlari.Clear();
        PuanlarDegisti();
        Guncellendi(zaman);
    }

    // ---- Analiz (GEREKSINIMLER §9.2) ----

    /// <summary>
    /// Açık uçlu sınav analizi. Kartlar, başarı oranı ve puan dağılımı girenlerin (elle puan girilenler dahil) düzeltilmiş puanından;
    /// soru ve çıktı analizi soru bazlı puanı olan öğrencilerden. Kimsenin soru bazlı puanı yoksa çıktı başarısı hesaplanamaz (boş).
    /// </summary>
    public AcikUcluAnalizi AcikUcluAnaliz(AnalizKurallari kurallar)
    {
        AcikUcluOlmali();
        if (!NotDuzenlemeTamam)
        {
            throw new IsKuraliHatasi("Analiz için sınav girişini tamamlayın.");
        }

        var tablo = NotTablosu();
        var girenler = tablo.Where(s => s.Girdi).ToList();
        var puanlar = girenler.Select(s => s.DuzeltilmisPuan).ToList();
        var tamPuanlar = SoruTamPuanlari;
        var ciktilar = SiraliCiktilar;

        var ogrenciler = girenler.Select(s =>
        {
            var sorular = s.Ogrenci is { Durum: OgrenciDurumu.Girdi, SoruPuanlari: { } sp }
                ? sp.Select((a, i) => new SoruPuani(i + 1, tamPuanlar[i], a)).ToList()
                : null;
            var basarilar = ciktilar.ToDictionary(
                c => c.Id,
                c => sorular is null ? null : CiktiBasariKurali.OgrenciBasarisi(sorular, c.Sorular.ToHashSet()));
            return new AcikOgrenciAnalizi(s, sorular, basarilar);
        }).ToList();

        var soruBazli = ogrenciler.Where(o => o.SoruPuanlari is not null).ToList();
        var soruAnalizleri = tamPuanlar.Select((p, i) =>
        {
            var alinanlar = soruBazli.Select(o => o.SoruPuanlari![i].Alinan).ToList();
            decimal? ortalama = alinanlar.Count == 0 ? null : alinanlar.Average();
            return new AcikSoruAnalizi(i + 1, p, alinanlar.Count, ortalama, ortalama is { } o && p > 0 ? o / p * 100 : null);
        }).ToList();

        var ciktiAnalizleri = ciktilar.Select(c => new CiktiAnalizi(
                c,
                c.Sorular.Sum(s => tamPuanlar[s - 1]),
                CiktiBasariKurali.Sinif(soruBazli.Select(o => o.CiktiBasarilari[c.Id]), kurallar.CiktiEsigi)))
            .ToList();

        return new AcikUcluAnalizi(
            kurallar,
            OzetIstatistik.Hesapla(tablo.Count, puanlar),
            SinavAnalizKurali.BasariOrani(puanlar, kurallar.GecmeEsigi),
            puanlar.Count(p => p >= kurallar.GecmeEsigi),
            SinavAnalizKurali.PuanDagilimi(puanlar, MaksPuan),
            soruBazli.Count,
            ogrenciler.Count - soruBazli.Count,
            soruAnalizleri,
            ciktiAnalizleri,
            ogrenciler);
    }

    private void PuanlarDegisti()
    {
        EslestirmeOnaylandi = false;
        NotDuzenlemeOnaylandi = false;
        _ogrenciler.Clear();
    }

    private void AcikUcluOlmali()
    {
        if (!AcikUclu)
        {
            throw new IsKuraliHatasi("Bu işlem yalnızca açık uçlu sınavda yapılabilir.");
        }
    }

    private void CoktanSecmeliOlmali()
    {
        if (AcikUclu)
        {
            throw new IsKuraliHatasi("Bu işlem açık uçlu sınavda yapılamaz.");
        }
    }
}

/// <param name="SoruPuanlari">Öğrencinin soru puanları (a(i,s), tam puan p(s) ile); soru bazlı puanı yoksa boş.</param>
public record AcikOgrenciAnalizi(NotSatiri Satir, IReadOnlyList<SoruPuani>? SoruPuanlari, IReadOnlyDictionary<Guid, decimal?> CiktiBasarilari);

/// <param name="Ortalama">Soru bazlı puanı olan öğrencilerin o sorudan aldığı ortalama puan; kimse yoksa boş.</param>
/// <param name="BasariYuzdesi">Ortalama / tam puan × 100.</param>
public record AcikSoruAnalizi(int SoruNo, decimal TamPuan, int OgrenciSayisi, decimal? Ortalama, decimal? BasariYuzdesi);

/// <param name="SoruBazliOgrenciSayisi">Soru ve çıktı analizine katılan (soru bazlı puanı olan) öğrenci sayısı.</param>
/// <param name="SoruPuansizGirenSayisi">Girmiş sayılan ama yalnız toplam puanı olan (ya da elle puan girilen) öğrenci sayısı.</param>
public record AcikUcluAnalizi(
    AnalizKurallari Kurallar,
    OzetIstatistik Ozet,
    decimal? BasariOrani,
    int BasariliSayisi,
    IReadOnlyList<int> PuanDagilimi,
    int SoruBazliOgrenciSayisi,
    int SoruPuansizGirenSayisi,
    IReadOnlyList<AcikSoruAnalizi> Sorular,
    IReadOnlyList<CiktiAnalizi> Ciktilar,
    IReadOnlyList<AcikOgrenciAnalizi> Ogrenciler)
{
    /// <summary>Kimsenin soru bazlı puanı yok: çıktı başarısı hesaplanamadı (arayüz bunu açıkça söyler, %0 gösterilmez).</summary>
    public bool SoruBazliPuanYok => SoruBazliOgrenciSayisi == 0;
}
