using Sds.Domain.Dersler;
using Sds.Domain.Eslestirme;
using Sds.Domain.Ogrenciler;
using Sds.Domain.Optik;

namespace Sds.Domain.Sinavlar;

/// <summary>
/// Bir dersin Vize / Final / Bütünleme sınavı (her ders + tür için tek kayıt). Sihirbazın durumu burada taslak olarak
/// saklanır; sayfa yenilense de kaybolmaz (GEREKSINIMLER §7).
/// <para>
/// Bir adım ancak öncekiler tamamsa tamamlanır. Önceki bir adım değişirse ona bağlı adımlar geçersiz olur:
/// optik dosyası değişirse anahtarın optikten seçilen satırları ve eşleştirme; sınıf listesi değişirse eşleştirme;
/// anahtar satırları ya da kitapçık sayısı değişirse eşleştirme sıfırlanır. Not düzenleme (4. adım) verileri öğrenci numarasına
/// bağlıdır ve bu sıfırlamalarda silinmez (bkz. <c>Sinav.NotDuzenleme.cs</c>).
/// </para>
/// </summary>
public partial class Sinav
{
    public const int SinifListesiEnFazla = 2;

    private readonly List<SinavDosyasi> _dosyalar = [];
    private readonly List<SinavOptikKaydi> _optikKayitlari = [];
    private readonly List<SinavListeOgrencisi> _listeOgrencileri = [];
    private readonly List<KitapcikAnahtari> _anahtarlar = [];
    private readonly List<SinavOgrencisi> _ogrenciler = [];

    public Guid Id { get; private set; }
    public Guid DersId { get; private set; }
    public SinavTuru Tur { get; private set; }
    public SinavFormati Format { get; private set; }
    public SinavDurumu Durum { get; private set; }
    public Guid OlusturanId { get; private set; }
    public DateTimeOffset OlusturmaTarihi { get; private set; }
    public DateTimeOffset GuncellemeTarihi { get; private set; }

    /// <summary>İsteğe bağlı sınav tarihi; raporlarda (TF-BM-SBA-01, analiz, dönem Excel'i) gösterilir. Hesaplara girmez.</summary>
    public DateOnly? SinavTarihi { get; private set; }

    /// <summary>Optik dosyası okunurken kullanılan form ayarının kopyası (snapshot); yönetici ayarı sonradan değişse de korunur.</summary>
    public OptikFormatAyari? OptikFormati { get; private set; }

    /// <summary>Optik cevap alanının uzunluğu; adım 2'de soru sayısı olarak önerilir.</summary>
    public int? OnerilenSoruSayisi { get; private set; }

    public decimal MaksPuan { get; private set; } = CevapAnahtariKurali.VarsayilanMaksPuan;

    /// <summary>Cevap anahtarı hiç kaydedilmediyse boş.</summary>
    public int? SoruSayisi { get; private set; }

    public int KitapcikSayisi { get; private set; } = 1;
    public bool DinamikPuan { get; private set; } = true;
    public bool CokluDogru { get; private set; }

    public bool AnahtarOnaylandi { get; private set; }
    public bool EslestirmeBaslatildi { get; private set; }
    public bool EslestirmeOnaylandi { get; private set; }

    public IReadOnlyCollection<SinavDosyasi> Dosyalar => _dosyalar;
    public IReadOnlyCollection<SinavOptikKaydi> OptikKayitlari => _optikKayitlari;
    public IReadOnlyCollection<SinavListeOgrencisi> ListeOgrencileri => _listeOgrencileri;
    public IReadOnlyCollection<KitapcikAnahtari> Anahtarlar => _anahtarlar;
    public IReadOnlyCollection<SinavOgrencisi> Ogrenciler => _ogrenciler;

    private Sinav()
    {
    }

    public Sinav(Guid dersId, SinavTuru tur, SinavFormati format, Guid olusturanId, DateTimeOffset zaman)
    {
        if (!Enum.IsDefined(tur))
        {
            throw new IsKuraliHatasi("Sınav türü geçersiz.");
        }

        if (!Enum.IsDefined(format))
        {
            throw new IsKuraliHatasi("Sınav formatı geçersiz.");
        }

        Id = Guid.NewGuid();
        DersId = dersId;
        Tur = tur;
        Format = format;
        Durum = SinavDurumu.Taslak;
        OlusturanId = olusturanId;
        OlusturmaTarihi = zaman;
        GuncellemeTarihi = zaman;
    }

    // ---- Durum ----

    public SinavDosyasi? OptikDosyasi => _dosyalar.FirstOrDefault(d => d.Tur == DosyaTuru.Optik);

    public IReadOnlyList<SinavDosyasi> SinifListeleri => _dosyalar.Where(d => d.Tur == DosyaTuru.SinifListesi).OrderBy(d => d.Sira).ToList();

    /// <summary>1. adım: çoktan seçmelide optik ve sınıf listesi, açık uçluda yalnız (puanlı) sınıf listesi.</summary>
    public bool DosyalarTamam => AcikUclu
        ? EtkinListe.Count > 0
        : OptikDosyasi is not null && _optikKayitlari.Any(k => !k.AnahtarSatiri) && EtkinListe.Count > 0;

    public bool AnahtarTamam => DosyalarTamam && AnahtarOnaylandi;

    public bool EslestirmeTamam => AnahtarTamam && EslestirmeOnaylandi;

    /// <summary>Tamamlanan son adım (0–5); sihirbaz bir sonrakinde açılır. 5 = sınav tamamlandı.</summary>
    public int TamamlananAdim => Durum == SinavDurumu.Tamamlandi ? 5 : NotDuzenlemeTamam ? 4 : EslestirmeTamam ? 3 : AnahtarTamam ? 2 : DosyalarTamam ? 1 : 0;

    // ---- Sınav tarihi ----

    public static readonly DateOnly SinavTarihiEnErken = new(2000, 1, 1);
    public static readonly DateOnly SinavTarihiEnGec = new(2099, 12, 31);

    /// <summary>
    /// Sınav tarihini girer ya da (<c>null</c>) temizler. Hesap verisi olmadığından tamamlanmış sınavda da değiştirilebilir;
    /// sınavın durumu ve adımları etkilenmez. Yalnız yazım hatalarını yakalamak için 2000–2099 dışı reddedilir.
    /// </summary>
    public void SinavTarihiBelirle(DateOnly? tarih, DateTimeOffset zaman)
    {
        if (tarih is { } t && (t < SinavTarihiEnErken || t > SinavTarihiEnGec))
        {
            throw new IsKuraliHatasi("Sınav tarihi geçersiz. 2000-2099 arasında bir tarih girin.");
        }

        SinavTarihi = tarih;
        Guncellendi(zaman);
    }

    // ---- Adım 1: dosyalar ----

    public int SiradakiListeNo => Enumerable.Range(1, SinifListesiEnFazla).FirstOrDefault(s => SinifListeleri.All(d => d.Sira != s));

    /// <summary>Optik dosyasını (varsa eskisinin yerine) kaydeder.</summary>
    public void OptikYukle(
        SinavDosyasi dosya, OptikFormatAyari format, int onerilenSoruSayisi, IEnumerable<SinavOptikKaydi> kayitlar, DateTimeOffset zaman)
    {
        CoktanSecmeliOlmali();
        TaslakOlmali();
        if (dosya.Tur != DosyaTuru.Optik)
        {
            throw new ArgumentException("Optik dosyası bekleniyordu.", nameof(dosya));
        }

        _dosyalar.RemoveAll(d => d.Tur == DosyaTuru.Optik);
        _dosyalar.Add(dosya);
        _optikKayitlari.Clear();
        _optikKayitlari.AddRange(kayitlar);
        OptikFormati = format;
        OnerilenSoruSayisi = onerilenSoruSayisi;
        OptikDegisti();
        Guncellendi(zaman);
    }

    public void OptikSil(DateTimeOffset zaman)
    {
        CoktanSecmeliOlmali();
        TaslakOlmali();
        _dosyalar.RemoveAll(d => d.Tur == DosyaTuru.Optik);
        _optikKayitlari.Clear();
        OptikFormati = null;
        OnerilenSoruSayisi = null;
        OptikDegisti();
        Guncellendi(zaman);
    }

    /// <summary>Sınıf listesi ekler (en fazla 2); dosyanın sırası <see cref="SiradakiListeNo"/> olmalıdır.</summary>
    public void SinifListesiEkle(SinavDosyasi dosya, IEnumerable<SinavListeOgrencisi> ogrenciler, DateTimeOffset zaman)
    {
        TaslakOlmali();
        if (SiradakiListeNo == 0)
        {
            throw new IsKuraliHatasi($"En fazla {SinifListesiEnFazla} sınıf listesi yüklenebilir. Yenisini yüklemek için önce birini kaldırın.");
        }

        if (dosya.Tur != DosyaTuru.SinifListesi || dosya.Sira != SiradakiListeNo)
        {
            throw new ArgumentException("Sınıf listesi dosyasının sırası hatalı.", nameof(dosya));
        }

        _dosyalar.Add(dosya);
        _listeOgrencileri.AddRange(ogrenciler);
        ListeDegisti();
        Guncellendi(zaman);
    }

    public void SinifListesiSil(int sira, DateTimeOffset zaman)
    {
        TaslakOlmali();
        if (_dosyalar.RemoveAll(d => d.Tur == DosyaTuru.SinifListesi && d.Sira == sira) == 0)
        {
            throw new IsKuraliHatasi("Sınıf listesi bulunamadı.");
        }

        _listeOgrencileri.RemoveAll(o => o.DosyaSira == sira);
        ListeDegisti();
        Guncellendi(zaman);
    }

    /// <summary>Adım 1'in "Sıfırla"sı: tüm dosyalar kaldırılır.</summary>
    public void DosyalariSifirla(DateTimeOffset zaman)
    {
        TaslakOlmali();
        _dosyalar.Clear();
        _listeOgrencileri.Clear();
        _optikKayitlari.Clear();
        OptikFormati = null;
        OnerilenSoruSayisi = null;
        OptikDegisti();
        Guncellendi(zaman);
    }

    /// <summary>İki listenin birleşimi (aynı numara kuralı: <see cref="ListeBirlestirme"/>).</summary>
    public ListeBirlestirme.Sonuc ListeBirlesimi() =>
        ListeBirlestirme.Birlestir(_listeOgrencileri.Select(o => new ListeKaydi(o.Id, o.DosyaSira, o.SatirNo, o.OgrenciNo, o.AdSoyad)));

    /// <summary>Eşleştirmeye giren sınıf listesi öğrencileri (liste sırasıyla).</summary>
    public IReadOnlyList<SinavListeOgrencisi> EtkinListe
    {
        get
        {
            var dahil = ListeBirlesimi().Kayitlar.Select(k => k.Id).ToHashSet();
            return _listeOgrencileri.Where(o => dahil.Contains(o.Id)).OrderBy(o => o.DosyaSira).ThenBy(o => o.SatirNo).ToList();
        }
    }

    // ---- Adım 2: cevap anahtarı ----

    /// <summary>Kaydedilmiş anahtar; hiç kaydedilmediyse <c>null</c>.</summary>
    public CevapAnahtariGirdisi? CevapAnahtari => SoruSayisi is not { } soru
        ? null
        : new CevapAnahtariGirdisi(
            MaksPuan, soru, KitapcikSayisi, DinamikPuan, CokluDogru, _anahtarlar.OrderBy(a => a.Kitapcik).Select(a => a.Girdi()).ToList());

    /// <summary>Anahtar olarak seçilen optik satırları; bunlar öğrenci sayılmaz.</summary>
    public IReadOnlySet<int> AnahtarSatirlari =>
        _anahtarlar.Where(a => a.KaynakSatirNo is not null).Select(a => a.KaynakSatirNo!.Value).ToHashSet();

    /// <summary>Taslağı kaydeder (eksik olabilir). Değişiklik olursa adım yeniden onaylanmalıdır.</summary>
    public void CevapAnahtariniKaydet(CevapAnahtariGirdisi girdi, DateTimeOffset zaman)
    {
        CoktanSecmeliOlmali();
        TaslakOlmali();
        DosyalarOlmali();
        var g = CevapAnahtariKurali.YapiyiDenetle(girdi);
        foreach (var satir in g.Kitapciklar.Select(k => k.KaynakSatirNo).OfType<int>())
        {
            if (_optikKayitlari.All(k => k.SatirNo != satir))
            {
                throw new IsKuraliHatasi($"Optik dosyasında {satir}. satır yok.");
            }
        }

        var eski = CevapAnahtari;
        if (eski is not null && AyniAnahtar(eski, g))
        {
            return;
        }

        var eslestirmeyiEtkiler = eski is null
            || eski.KitapcikSayisi != g.KitapcikSayisi
            || !KaynakSatirlari(eski).SetEquals(KaynakSatirlari(g));
        var (eskiSoru, eskiKitapcik) = (SoruSayisi, KitapcikSayisi);

        MaksPuan = g.MaksPuan;
        SoruSayisi = g.SoruSayisi;
        KitapcikSayisi = g.KitapcikSayisi;
        DinamikPuan = g.DinamikPuan;
        CokluDogru = g.CokluDogru;
        _anahtarlar.RemoveAll(a => g.Kitapciklar.All(k => k.Kitapcik != a.Kitapcik));
        foreach (var k in g.Kitapciklar)
        {
            var anahtar = _anahtarlar.FirstOrDefault(a => a.Kitapcik == k.Kitapcik);
            if (anahtar is null)
            {
                anahtar = new KitapcikAnahtari(Id, k.Kitapcik);
                _anahtarlar.Add(anahtar);
            }

            anahtar.Guncelle(k);
        }

        AnahtarYapisiDegisti(eskiSoru, eskiKitapcik);
        AnahtarOnaylandi = false;
        NotDuzenlemeOnaylandi = false;
        if (eslestirmeyiEtkiler)
        {
            EslestirmeyiTemizle();
        }

        Guncellendi(zaman);
    }

    /// <summary>Adım 2'nin "İleri"si: anahtar eksiksizse adım tamamlanır ve eşleştirme (ilk kez) başlatılır.</summary>
    public void CevapAnahtariniTamamla(DateTimeOffset zaman)
    {
        CoktanSecmeliOlmali();
        TaslakOlmali();
        DosyalarOlmali();
        var anahtar = CevapAnahtari ?? throw new IsKuraliHatasi("Cevap anahtarı girilmedi.");
        var hatalar = CevapAnahtariKurali.TamamlanmaHatalari(anahtar);
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar));
        }

        AnahtarOnaylandi = true;
        if (!EslestirmeBaslatildi)
        {
            EslestirmeyiBaslat();
        }

        // Eşleştirmeyi etkilemeyen anahtar düzeltmesinde (örn. bir sorunun cevabı) sınav öğrencileri korunur; ham puanları yeni anahtarla hesaplanır.
        foreach (var o in _ogrenciler.Where(o => o.Durum == OgrenciDurumu.Girdi))
        {
            o.HamPuanYaz(HamPuanHesapla(_optikKayitlari.Single(k => k.SatirNo == o.OptikSatirNo), o.Kitapcik!));
        }

        Guncellendi(zaman);
    }

    public void CevapAnahtariniSifirla(DateTimeOffset zaman)
    {
        TaslakOlmali();
        var (eskiSoru, eskiKitapcik) = (SoruSayisi, KitapcikSayisi);
        MaksPuan = CevapAnahtariKurali.VarsayilanMaksPuan;
        SoruSayisi = null;
        KitapcikSayisi = 1;
        DinamikPuan = true;
        CokluDogru = false;
        _anahtarlar.Clear();
        AnahtarYapisiDegisti(eskiSoru, eskiKitapcik);
        AnahtarOnaylandi = false;
        EslestirmeyiTemizle();
        Guncellendi(zaman);
    }

    /// <summary>Adımı engellemeyen uyarılar: kitapçığı belirsiz kayıtlar, optikle farklı soru sayısı, seçilen satırın kitapçığı.</summary>
    public IReadOnlyList<string> AnahtarUyarilari()
    {
        var uyarilar = new List<string>();
        if (CevapAnahtari is not { } anahtar)
        {
            return uyarilar;
        }

        if (OnerilenSoruSayisi is { } onerilen && onerilen != anahtar.SoruSayisi)
        {
            uyarilar.Add($"Optik dosyasındaki cevap alanı {onerilen} soruluk; soru sayısı {anahtar.SoruSayisi} girildi.");
        }

        foreach (var k in anahtar.Kitapciklar.Where(k => k.KaynakSatirNo is not null))
        {
            var satir = _optikKayitlari.First(o => o.SatirNo == k.KaynakSatirNo);
            if (anahtar.KitapcikSayisi > 1 && satir.Kitapcik is { } optikteki && optikteki != k.Kitapcik)
            {
                uyarilar.Add($"{k.Kitapcik} kitapçığı için seçilen {satir.SatirNo}. satırın kitapçık alanı '{optikteki}'.");
            }
        }

        var belirsiz = OgrenciOptikKayitlari.Count(o => Kitapciklar.Etkin(o.Kitapcik, null, anahtar.KitapcikSayisi) is null);
        if (belirsiz > 0)
        {
            uyarilar.Add(
                $"{belirsiz} optik kaydının kitapçık bilgisi boş ya da tanımlı kitapçıklardan ({string.Join(", ", Kitapciklar.Harfler(anahtar.KitapcikSayisi))}) biri değil. " +
                "Eşleştirme adımında bu kayıtların kitapçığını seçmeniz gerekecek.");
        }

        return uyarilar;
    }

    private static bool AyniAnahtar(CevapAnahtariGirdisi a, CevapAnahtariGirdisi b) =>
        a.MaksPuan == b.MaksPuan && a.SoruSayisi == b.SoruSayisi && a.KitapcikSayisi == b.KitapcikSayisi
        && a.DinamikPuan == b.DinamikPuan && a.CokluDogru == b.CokluDogru
        && a.Kitapciklar.Count == b.Kitapciklar.Count
        && a.Kitapciklar.Zip(b.Kitapciklar).All(x =>
            x.First.Kitapcik == x.Second.Kitapcik && x.First.KaynakSatirNo == x.Second.KaynakSatirNo
            && x.First.Cevaplar.SequenceEqual(x.Second.Cevaplar) && x.First.Puanlar.SequenceEqual(x.Second.Puanlar));

    private static HashSet<int> KaynakSatirlari(CevapAnahtariGirdisi g) =>
        g.Kitapciklar.Select(k => k.KaynakSatirNo).OfType<int>().ToHashSet();

    // ---- Adım 3: eşleştirme ----

    /// <summary>
    /// Öğrenci kayıtları (satır sırasıyla): anahtar olarak seçilen satırlar ve numarası anahtar numarası (<c>000000000</c>) olan
    /// satırlar dışındakiler. Anahtar numaralı satır anahtar olarak seçilmese de öğrenci sayılmaz.
    /// </summary>
    public IReadOnlyList<SinavOptikKaydi> OgrenciOptikKayitlari
    {
        get
        {
            var anahtarSatirlari = AnahtarSatirlari;
            return _optikKayitlari.Where(k => !k.AnahtarSatiri && !anahtarSatirlari.Contains(k.SatirNo)).OrderBy(k => k.SatirNo).ToList();
        }
    }

    public string? EtkinKitapcik(SinavOptikKaydi kayit) => Kitapciklar.Etkin(kayit.Kitapcik, kayit.SeciliKitapcik, KitapcikSayisi);

    /// <summary>
    /// Eşleşmemiş ve göz ardı edilmemiş kayıtlar arasındaki öneriler: önce benzer numara, sonra okunamayan haneli numaralar
    /// (okunamayan hane joker), bunlardan öneri almayan kayıtlar (numarası boş ya da tutmayanlar) için ad soyad benzerliği.
    /// </summary>
    public IReadOnlyList<EslesmeOnerisi> Oneriler()
    {
        if (!EslestirmeBaslatildi)
        {
            return [];
        }

        var eslesenListe = EslesenListeIdleri();
        var optik = OgrenciOptikKayitlari.Where(k => k.EslesenListeOgrenciId is null && !k.GozArdi)
            .Select(k => new EslestirmeAdayi(k.Id, k.OgrenciNo, k.AdSoyad)).ToList();
        var liste = EtkinListe.Where(o => !o.GozArdi && !eslesenListe.Contains(o.Id))
            .Select(o => new EslestirmeAdayi(o.Id, o.OgrenciNo, o.AdSoyad)).ToList();

        var oneriler = new List<EslesmeOnerisi>();
        void Ekle(Func<IReadOnlyList<EslestirmeAdayi>, IReadOnlyList<EslestirmeAdayi>, IReadOnlyList<EslesmeCifti>> kural, OneriTuru tur)
        {
            var onerilenOptik = oneriler.Select(o => o.OptikId).ToHashSet();
            var onerilenListe = oneriler.Select(o => o.ListeId).ToHashSet();
            var ciftler = kural(
                optik.Where(o => !onerilenOptik.Contains(o.Id)).ToList(),
                liste.Where(l => !onerilenListe.Contains(l.Id)).ToList());
            oneriler.AddRange(ciftler.Select(c => new EslesmeOnerisi(c.OptikId, c.ListeId, tur)));
        }

        Ekle(EslestirmeKurali.Oneriler, OneriTuru.BenzerNumara);
        Ekle(EslestirmeKurali.OkunamayanHaneOnerileri, OneriTuru.OkunamayanHane);
        Ekle(EslestirmeKurali.AdOnerileri, OneriTuru.BenzerAd);
        return oneriler;
    }

    public void Eslestir(Guid optikId, Guid listeId, EslesmeKaynagi kaynak, DateTimeOffset zaman)
    {
        EslestirmeOlmali();
        var optik = OptikKaydi(optikId);
        var liste = ListeOgrencisi(listeId);
        if (optik.EslesenListeOgrenciId is not null)
        {
            throw new IsKuraliHatasi($"Optik kaydı ({optik.SatirNo}. satır) zaten eşleştirilmiş.");
        }

        if (EslesenListeIdleri().Contains(listeId))
        {
            throw new IsKuraliHatasi($"{liste.OgrenciNo} numaralı öğrenci zaten eşleştirilmiş.");
        }

        if (optik.GozArdi || liste.GozArdi)
        {
            throw new IsKuraliHatasi("Göz ardı edilen kayıt eşleştirilemez; önce göz ardı etmeyi geri alın.");
        }

        if (kaynak == EslesmeKaynagi.Otomatik
            || (kaynak == EslesmeKaynagi.Oneri && !Oneriler().Any(o => o.OptikId == optikId && o.ListeId == listeId)))
        {
            throw new IsKuraliHatasi("Bu eşleştirme bir öneri değil; elle eşleştirin.");
        }

        optik.Eslestir(listeId, kaynak);
        EslestirmeDegisti(zaman);
    }

    /// <summary>"Geri Al": eşleşme çözülür (otomatik eşleşmeler de çözülebilir).</summary>
    public void EslesmeyiCoz(Guid optikId, DateTimeOffset zaman)
    {
        EslestirmeOlmali();
        var optik = OptikKaydi(optikId);
        if (optik.EslesenListeOgrenciId is null)
        {
            throw new IsKuraliHatasi("Bu kayıt eşleştirilmemiş.");
        }

        optik.EslesmeyiCoz();
        EslestirmeDegisti(zaman);
    }

    /// <summary>Tekil ya da toplu göz ardı etme (ve geri alma). Eşleşmiş kayıt göz ardı edilemez.</summary>
    public void GozArdiEt(IReadOnlyCollection<Guid> optikIdleri, IReadOnlyCollection<Guid> listeIdleri, bool gozArdi, DateTimeOffset zaman)
    {
        EslestirmeOlmali();
        var optikler = optikIdleri.Select(OptikKaydi).ToList();
        var listedekiler = listeIdleri.Select(ListeOgrencisi).ToList();
        var eslesenListe = EslesenListeIdleri();
        if (gozArdi && (optikler.Any(o => o.EslesenListeOgrenciId is not null) || listedekiler.Any(l => eslesenListe.Contains(l.Id))))
        {
            throw new IsKuraliHatasi("Eşleşmiş kayıt göz ardı edilemez; önce eşleşmeyi geri alın.");
        }

        optikler.ForEach(o => o.GozArdiAyarla(gozArdi));
        listedekiler.ForEach(l => l.GozArdiAyarla(gozArdi));
        EslestirmeDegisti(zaman);
    }

    /// <summary>Birden fazla kitapçıklı sınavda kaydın kitapçığını elle seçer (<c>null</c> = optikteki değere dön).</summary>
    public void KitapcikSec(Guid optikId, string? kitapcik, DateTimeOffset zaman)
    {
        EslestirmeOlmali();
        if (KitapcikSayisi == 1)
        {
            throw new IsKuraliHatasi("Sınav tek kitapçıklı; tüm kayıtlar A kitapçığı sayılır.");
        }

        var harf = kitapcik?.Trim().ToUpperInvariant();
        if (harf is not null && !Kitapciklar.Harfler(KitapcikSayisi).Contains(harf))
        {
            throw new IsKuraliHatasi($"Kitapçık {string.Join(", ", Kitapciklar.Harfler(KitapcikSayisi))} olmalıdır.");
        }

        OptikKaydi(optikId).KitapcikSec(harf);
        EslestirmeDegisti(zaman);
    }

    /// <summary>Adım 3'ün "Sıfırla"sı: elle yapılanlar silinir, numarası birebir tutanlar yeniden eşleşir.</summary>
    public void EslestirmeyiSifirla(DateTimeOffset zaman)
    {
        EslestirmeOlmali();
        EslestirmeyiBaslat();
        Guncellendi(zaman);
    }

    public IReadOnlyList<string> EslestirmeTamamlanmaHatalari()
    {
        var hatalar = new List<string>();
        var optik = OgrenciOptikKayitlari;
        var acikta = optik.Count(o => o.EslesenListeOgrenciId is null && !o.GozArdi);
        if (acikta > 0)
        {
            hatalar.Add($"{acikta} optik kaydı eşleştirilmedi. Her optik kaydını bir öğrenciyle eşleştirin ya da göz ardı edin.");
        }

        var kitapciksiz = optik.Count(o => o.EslesenListeOgrenciId is not null && EtkinKitapcik(o) is null);
        if (kitapciksiz > 0)
        {
            hatalar.Add($"{kitapciksiz} eşleşmiş kaydın kitapçığı belirsiz. Her biri için kitapçığı seçin.");
        }

        return hatalar;
    }

    /// <summary>
    /// Adım 3'ün "İleri"si: sınav öğrencileri oluşur. Eşleşenler girdi (ham puanları hesaplanır), listede olup optikte olmayanlar girmedi
    /// (puan <see cref="SinavOgrencisi.GirmediPuani"/>), göz ardı edilenler (iki taraftan da) göz ardı. Öğrenciler her seferinde baştan
    /// oluşur; not düzenleme verileri numaraya bağlı olduğu için korunur.
    /// </summary>
    public void EslestirmeyiTamamla(DateTimeOffset zaman)
    {
        TaslakOlmali();
        EslestirmeOlmali();
        var hatalar = EslestirmeTamamlanmaHatalari();
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar));
        }

        var optik = OgrenciOptikKayitlari;
        var eslesen = optik.Where(o => o.EslesenListeOgrenciId is not null).ToDictionary(o => o.EslesenListeOgrenciId!.Value);

        _ogrenciler.Clear();
        foreach (var l in EtkinListe)
        {
            var o = eslesen.GetValueOrDefault(l.Id);
            var durum = o is not null ? OgrenciDurumu.Girdi : l.GozArdi ? OgrenciDurumu.GozArdi : OgrenciDurumu.Girmedi;
            var kitapcik = o is null ? null : EtkinKitapcik(o);
            _ogrenciler.Add(new SinavOgrencisi(Id, l.OgrenciNo, l.AdSoyad, durum, o, kitapcik, o is null ? null : HamPuanHesapla(o, kitapcik!)));
        }

        foreach (var o in optik.Where(o => o.GozArdi))
        {
            _ogrenciler.Add(new SinavOgrencisi(Id, o.OgrenciNo, o.AdSoyad, OgrenciDurumu.GozArdi, o, EtkinKitapcik(o), null));
        }

        EslestirmeOnaylandi = true;
        NotDuzenlemeOnaylandi = false;
        Guncellendi(zaman);
    }

    private HashSet<Guid> EslesenListeIdleri() =>
        OgrenciOptikKayitlari.Where(k => k.EslesenListeOgrenciId is not null).Select(k => k.EslesenListeOgrenciId!.Value).ToHashSet();

    private SinavOptikKaydi OptikKaydi(Guid id) =>
        OgrenciOptikKayitlari.FirstOrDefault(k => k.Id == id) ?? throw new IsKuraliHatasi("Optik kaydı bulunamadı.");

    private SinavListeOgrencisi ListeOgrencisi(Guid id) =>
        EtkinListe.FirstOrDefault(o => o.Id == id) ?? throw new IsKuraliHatasi("Sınıf listesi öğrencisi bulunamadı.");

    /// <summary>Numarası birebir tutan kayıtlar otomatik eşleşir; önceki kararlar silinir.</summary>
    private void EslestirmeyiBaslat()
    {
        EslestirmeyiTemizle();
        var ciftler = EslestirmeKurali.TamEslesmeler(
            OgrenciOptikKayitlari.Select(k => new EslestirmeAdayi(k.Id, k.OgrenciNo)),
            EtkinListe.Select(o => new EslestirmeAdayi(o.Id, o.OgrenciNo)));
        var optik = _optikKayitlari.ToDictionary(k => k.Id);
        foreach (var c in ciftler)
        {
            optik[c.OptikId].Eslestir(c.ListeId, EslesmeKaynagi.Otomatik);
        }

        EslestirmeBaslatildi = true;
    }

    private void EslestirmeyiTemizle()
    {
        _optikKayitlari.ForEach(k => k.Temizle());
        _listeOgrencileri.ForEach(o => o.GozArdiAyarla(false));
        _ogrenciler.Clear();
        EslestirmeBaslatildi = false;
        EslestirmeOnaylandi = false;
        NotDuzenlemeOnaylandi = false;
    }

    private void EslestirmeDegisti(DateTimeOffset zaman)
    {
        EslestirmeOnaylandi = false;
        NotDuzenlemeOnaylandi = false;
        _ogrenciler.Clear();
        Guncellendi(zaman);
    }

    /// <summary>Sınıf listesi değişince eşleştirme baştan yapılır; anahtar onaylıysa tam eşleşmeler hemen yeniden kurulur.</summary>
    private void ListeDegisti()
    {
        EslestirmeyiTemizle();
        if (AnahtarTamam && !AcikUclu)
        {
            EslestirmeyiBaslat();
        }
    }

    /// <summary>Optik değişince anahtarın optikten seçilen satırları geçersiz olur (anahtarın kendisi korunur).</summary>
    private void OptikDegisti()
    {
        _anahtarlar.ForEach(a => a.KaynagiKaldir());
        AnahtarOnaylandi = false;
        EslestirmeyiTemizle();
    }

    private void TaslakOlmali()
    {
        if (Durum != SinavDurumu.Taslak)
        {
            throw new IsKuraliHatasi("Tamamlanmış sınavda sihirbaz adımları değiştirilemez.");
        }
    }

    private void DosyalarOlmali()
    {
        if (!DosyalarTamam)
        {
            throw new IsKuraliHatasi(AcikUclu ? "Önce sınıf listesini yükleyin." : "Önce optik dosyasını ve sınıf listesini yükleyin.");
        }
    }

    private void EslestirmeOlmali()
    {
        CoktanSecmeliOlmali();
        if (!AnahtarTamam || !EslestirmeBaslatildi)
        {
            throw new IsKuraliHatasi("Önce cevap anahtarı adımını tamamlayın.");
        }
    }

    private void Guncellendi(DateTimeOffset zaman) => GuncellemeTarihi = zaman;
}
