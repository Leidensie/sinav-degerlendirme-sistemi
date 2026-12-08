using Sds.Domain.Puanlama;

namespace Sds.Domain.Sinavlar;

/// <summary>
/// Sihirbazın 4. adımı: not düzenleme (GEREKSINIMLER §7.4). Ek not kalemleri, değerleri ve elle düzeltmeler öğrenci numarasına
/// bağlıdır, sınav öğrencilerine değil: eşleştirme adımı (ya da daha önceki bir adım) değişip sınav öğrencileri baştan oluşsa da
/// silinmez, aynı numaralı öğrenciye yeniden uygulanır. Yalnızca adımın onayı düşer. Sınava girmeyen öğrencinin değerleri saklanır
/// ama uygulanmaz; ancak "Girmedi" görünen öğrenciye elle puan girilirse (optik kağıdı okunamadı / kayboldu) öğrenci sınava girmiş
/// sayılır (<see cref="NotSatiri.ElleGirdi"/>).
/// </summary>
public partial class Sinav
{
    private readonly List<EkNotKalemi> _ekNotKalemleri = [];
    private readonly List<ElleDuzeltme> _elleDuzeltmeler = [];

    public bool NotDuzenlemeOnaylandi { get; private set; }

    public bool NotDuzenlemeTamam => EslestirmeTamam && NotDuzenlemeOnaylandi;

    public IReadOnlyCollection<EkNotKalemi> EkNotKalemleri => _ekNotKalemleri;

    /// <summary>Elle düzeltme geçmişinin tamamı (sırasıyla okumak için <see cref="ElleDuzeltme.Sira"/>).</summary>
    public IReadOnlyCollection<ElleDuzeltme> ElleDuzeltmeler => _elleDuzeltmeler;

    public IReadOnlyList<EkNotKalemi> SiraliKalemler => _ekNotKalemleri.OrderBy(k => k.Sira).ToList();

    public decimal AgirlikToplami => _ekNotKalemleri.Sum(k => k.Agirlik ?? 0);

    /// <summary>Tablodaki öğrenciler: sınava girenler ve girmeyenler (göz ardı edilenler hariç), numara sırasıyla.</summary>
    public IReadOnlyList<SinavOgrencisi> NotOgrencileri =>
        _ogrenciler.Where(o => o.Durum != OgrenciDurumu.GozArdi).OrderBy(o => o.OgrenciNo, StringComparer.Ordinal).ToList();

    public IReadOnlyList<NotSatiri> NotTablosu()
    {
        var kalemler = SiraliKalemler;
        var gecerli = GecerliDuzeltmeler();
        return NotOgrencileri.Select(o => Satir(o, kalemler, gecerli)).ToList();
    }

    public OzetIstatistik NotIstatistigi()
    {
        var tablo = NotTablosu();
        return OzetIstatistik.Hesapla(tablo.Count, tablo.Where(s => s.Girdi).Select(s => s.DuzeltilmisPuan).ToList());
    }

    /// <summary>
    /// Değeri ya da elle düzeltmesi olup artık tabloda bulunmayan numaralar (sınıf listesinden çıkmış ya da göz ardı edilmiş).
    /// Kayıtlar silinmez; öğrenci geri gelirse yeniden uygulanır.
    /// </summary>
    public IReadOnlyList<string> TablodaOlmayanNumaralar()
    {
        var tablodaki = NotOgrencileri.Select(o => o.OgrenciNo).ToHashSet();
        return _ekNotKalemleri.SelectMany(k => k.Degerler.Select(d => d.OgrenciNo))
            .Concat(GecerliDuzeltmeler().Keys.Select(k => k.OgrenciNo))
            .Where(no => !tablodaki.Contains(no))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    public EkNotKalemi EkNotKalemiEkle(string ad, EkNotTuru tur, decimal? agirlik, Guid kullaniciId, DateTimeOffset zaman)
    {
        NotDuzenlemeOlmali();
        var (temizAd, temizAgirlik) = KalemDenetle(null, ad, tur, agirlik);
        var kalem = new EkNotKalemi(Id, temizAd, tur, temizAgirlik, _ekNotKalemleri.Select(k => k.Sira).DefaultIfEmpty(0).Max() + 1, kullaniciId, zaman);
        _ekNotKalemleri.Add(kalem);
        NotlarDegisti(zaman);
        return kalem;
    }

    /// <summary>Ad, tür ve ağırlık değişebilir; tür değişirse mevcut değerler yeni türün aralığına uymalıdır.</summary>
    public void EkNotKalemiGuncelle(Guid kalemId, string ad, EkNotTuru tur, decimal? agirlik, DateTimeOffset zaman)
    {
        NotDuzenlemeOlmali();
        var kalem = Kalem(kalemId);
        var (temizAd, temizAgirlik) = KalemDenetle(kalem, ad, tur, agirlik);
        var (enAz, enFazla) = EkNotKurali.DegerAraligi(tur, MaksPuan);
        if (kalem.Degerler.Any(d => d.Deger < enAz || d.Deger > enFazla))
        {
            throw new IsKuraliHatasi(
                $"Kalemin girilmiş değerleri yeni türün aralığına ({enAz:0.##} – {enFazla:0.##}) uymuyor. Önce değerleri düzeltin.");
        }

        kalem.Guncelle(temizAd, tur, temizAgirlik);
        NotlarDegisti(zaman);
    }

    public void EkNotKalemiSil(Guid kalemId, DateTimeOffset zaman)
    {
        NotDuzenlemeOlmali();
        _ekNotKalemleri.Remove(Kalem(kalemId));
        NotlarDegisti(zaman);
    }

    /// <summary>
    /// Tablodan tek tek, "herkese aynı değer" ya da Excel'den gelen değerleri yazar (<c>null</c> = değeri sil). Önce hepsi denetlenir;
    /// biri hatalıysa hiçbiri yazılmaz. Numara tablodaki bir öğrenciye (girmeyenler dahil) ait olmalıdır.
    /// </summary>
    public void EkNotDegerleriniYaz(Guid kalemId, IReadOnlyCollection<(string OgrenciNo, decimal? Deger)> degerler, Guid kullaniciId, DateTimeOffset zaman)
    {
        NotDuzenlemeOlmali();
        var kalem = Kalem(kalemId);
        var tablodaki = NotOgrencileri.Select(o => o.OgrenciNo).ToHashSet();
        var temiz = degerler.Select(d =>
        {
            if (!tablodaki.Contains(d.OgrenciNo))
            {
                throw new IsKuraliHatasi($"{d.OgrenciNo} numaralı öğrenci bu sınavın listesinde yok.");
            }

            return (d.OgrenciNo, Deger: d.Deger is { } v ? EkNotKurali.DegerDenetle(kalem.Tur, MaksPuan, v, d.OgrenciNo) : (decimal?)null);
        }).ToList();

        foreach (var (no, deger) in temiz)
        {
            kalem.DegerYaz(no, deger, kullaniciId, zaman);
        }

        NotlarDegisti(zaman);
    }

    /// <summary>
    /// Ham ya da düzeltilmiş puanı elle değiştirir (<c>null</c> = düzeltmeyi kaldır). Puan 0 ile Maks arasında tam sayı olmalıdır.
    /// "Girmedi" görünen öğrenciye de puan girilebilir (optik kağıdı okunamadı / kayboldu): açıklama zorunludur, öğrenci sınava girmiş
    /// sayılır ve istatistiklere katılır. Düzeltme kaldırılınca yeniden "Girmedi" olur.
    /// </summary>
    public void ElleDuzelt(string ogrenciNo, PuanAlani alan, decimal? yeniPuan, string? aciklama, Guid kullaniciId, DateTimeOffset zaman)
    {
        NotDuzenlemeOlmali();
        if (!Enum.IsDefined(alan))
        {
            throw new IsKuraliHatasi("Düzeltilecek puan alanı geçersiz.");
        }

        var ogrenci = NotOgrencileri.FirstOrDefault(o => o.OgrenciNo == ogrenciNo)
            ?? throw new IsKuraliHatasi($"{ogrenciNo} numaralı öğrenci bu sınavın listesinde yok.");
        var girmedi = ogrenci.Durum != OgrenciDurumu.Girdi;
        var temizAciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim();
        if (temizAciklama is { Length: > 500 })
        {
            throw new IsKuraliHatasi("Açıklama en fazla 500 karakter olabilir.");
        }

        if (girmedi && yeniPuan is not null && temizAciklama is null)
        {
            throw new IsKuraliHatasi(
                "Sınava girmedi görünen öğrenciye puan girerken açıklama zorunludur (örn. \"Optik kağıdı okunamadı\").");
        }

        if (yeniPuan is { } p && (p < 0 || p > MaksPuan || p != decimal.Truncate(p)))
        {
            throw new IsKuraliHatasi($"Puan 0 ile {MaksPuan:0.##} arasında bir tam sayı olmalıdır.");
        }

        var gecerli = GecerliDuzeltmeler();
        var satir = Satir(ogrenci, SiraliKalemler, gecerli);
        var mevcut = Etkin(ogrenci, gecerli.GetValueOrDefault((ogrenciNo, alan)));
        if (yeniPuan is null && mevcut is null)
        {
            throw new IsKuraliHatasi("Bu puan elle düzeltilmemiş.");
        }

        if (yeniPuan is not null && mevcut?.YeniPuan == yeniPuan)
        {
            return;
        }

        // Girmeyen öğrencide "-1" puan değil "puan yok" demektir; geçmişe boş yazılır.
        static decimal? Puan(decimal p) => p == SinavOgrencisi.GirmediPuani ? null : p;
        var (eski, hesaplanan) = alan == PuanAlani.HamPuan
            ? (satir.HamPuan, satir.HesaplananHam)
            : (satir.DuzeltilmisPuan, satir.HesaplananDuzeltilmis);

        _elleDuzeltmeler.Add(new ElleDuzeltme(
            Id, SiradakiDuzeltmeNo(), ogrenciNo, alan, Puan(eski), yeniPuan, Puan(hesaplanan), temizAciklama, girmedi, kullaniciId, zaman));
        NotlarDegisti(zaman);
    }

    /// <summary>4. adımın "Sıfırla"sı: tüm kalemler silinir, elle düzeltmeler kaldırılır (geçmiş kaydı kalır).</summary>
    public void NotDuzenlemeyiSifirla(Guid kullaniciId, DateTimeOffset zaman)
    {
        NotDuzenlemeOlmali();
        _ekNotKalemleri.Clear();
        foreach (var d in GecerliDuzeltmeler().Values)
        {
            _elleDuzeltmeler.Add(new ElleDuzeltme(
                Id, SiradakiDuzeltmeNo(), d.OgrenciNo, d.Alan, d.YeniPuan, null, null, "Not düzenleme sıfırlandı.", d.GirmeyeneGirildi, kullaniciId, zaman));
        }

        NotlarDegisti(zaman);
    }

    /// <summary>4. adımın "İleri"si.</summary>
    public void NotDuzenlemeyiTamamla(DateTimeOffset zaman)
    {
        NotDuzenlemeOlmali();
        NotDuzenlemeOnaylandi = true;
        Guncellendi(zaman);
    }

    private NotSatiri Satir(SinavOgrencisi o, IReadOnlyList<EkNotKalemi> kalemler, IReadOnlyDictionary<(string, PuanAlani), ElleDuzeltme> gecerli)
    {
        var degerler = kalemler.ToDictionary(k => k.Id, k => k.Deger(o.OgrenciNo));
        var hamDuzeltmesi = gecerli.GetValueOrDefault((o.OgrenciNo, PuanAlani.HamPuan));
        var sonDuzeltmesi = gecerli.GetValueOrDefault((o.OgrenciNo, PuanAlani.DuzeltilmisPuan));
        if (o.Durum != OgrenciDurumu.Girdi)
        {
            const decimal girmedi = SinavOgrencisi.GirmediPuani;
            var elleHam = Etkin(o, hamDuzeltmesi);
            var elleSon = Etkin(o, sonDuzeltmesi);
            if (elleHam is null && elleSon is null)
            {
                // Değerler ve (girmişken yapılmış) düzeltmeler saklanır ama uygulanmaz.
                return new NotSatiri(o, girmedi, girmedi, degerler, girmedi, girmedi, hamDuzeltmesi, sonDuzeltmesi, false, false);
            }

            // Optik kaydı yok ama hoca puan girdi: sınava girmiş sayılır. Yalnız düzeltilmiş puan girildiyse ham puan yoktur.
            var elleHamPuan = elleHam?.YeniPuan ?? girmedi;
            var elleHesaplanan = elleHam is null ? girmedi : Duzeltilmis(elleHamPuan, kalemler, degerler);
            return new NotSatiri(
                o, girmedi, elleHamPuan, degerler, elleHesaplanan, elleSon?.YeniPuan ?? elleHesaplanan, elleHam, elleSon, false, false, ElleGirdi: true);
        }

        var hesaplananHam = o.HamPuan ?? 0;
        var ham = hamDuzeltmesi?.YeniPuan ?? hesaplananHam;
        var hesaplanan = Duzeltilmis(ham, kalemler, degerler);
        return new NotSatiri(
            o,
            hesaplananHam,
            ham,
            degerler,
            hesaplanan,
            sonDuzeltmesi?.YeniPuan ?? hesaplanan,
            hamDuzeltmesi,
            sonDuzeltmesi,
            hamDuzeltmesi is not null && hamDuzeltmesi.HesaplananPuan != hesaplananHam,
            sonDuzeltmesi is not null && sonDuzeltmesi.HesaplananPuan != hesaplanan);
    }

    private decimal Duzeltilmis(decimal ham, IReadOnlyList<EkNotKalemi> kalemler, IReadOnlyDictionary<Guid, decimal?> degerler) =>
        DuzeltilmisPuanKurali.Hesapla(ham, kalemler.Select(k => new KalemDegeri(k.Tur, k.Agirlik, degerler[k.Id])).ToList(), MaksPuan);

    /// <summary>
    /// Öğrenciye uygulanan düzeltme. Girmeyen öğrencide yalnızca o "Girmedi" iken girilen puanlar uygulanır; öğrenci girmişken yapılıp
    /// sonradan (eşleşme çözülünce) girmedi olan düzeltmeler saklanır ama uygulanmaz.
    /// </summary>
    private static ElleDuzeltme? Etkin(SinavOgrencisi o, ElleDuzeltme? d) =>
        o.Durum == OgrenciDurumu.Girdi || d is { GirmeyeneGirildi: true } ? d : null;

    /// <summary>(numara, alan) → geçerli düzeltme; son kaydı "kaldırıldı" olanlar dahil edilmez.</summary>
    private Dictionary<(string OgrenciNo, PuanAlani Alan), ElleDuzeltme> GecerliDuzeltmeler() =>
        _elleDuzeltmeler.GroupBy(d => (d.OgrenciNo, d.Alan))
            .Select(g => g.MaxBy(d => d.Sira)!)
            .Where(d => d.YeniPuan is not null)
            .ToDictionary(d => (d.OgrenciNo, d.Alan));

    private int SiradakiDuzeltmeNo() => _elleDuzeltmeler.Select(d => d.Sira).DefaultIfEmpty(0).Max() + 1;

    private (string Ad, decimal? Agirlik) KalemDenetle(EkNotKalemi? kalem, string ad, EkNotTuru tur, decimal? agirlik)
    {
        var temizAd = EkNotKurali.AdDenetle(ad);
        var temizAgirlik = EkNotKurali.AgirlikDenetle(tur, agirlik);
        var anahtar = TurkceMetin.AsciiBuyukHarf(temizAd);
        if (_ekNotKalemleri.Any(k => k != kalem && TurkceMetin.AsciiBuyukHarf(k.Ad) == anahtar))
        {
            throw new IsKuraliHatasi($"Bu sınavda '{temizAd}' adlı bir kalem zaten var.");
        }

        EkNotKurali.AgirlikToplaminiDenetle(_ekNotKalemleri.Where(k => k != kalem).Sum(k => k.Agirlik ?? 0) + (temizAgirlik ?? 0));
        return (temizAd, temizAgirlik);
    }

    private EkNotKalemi Kalem(Guid id) =>
        _ekNotKalemleri.FirstOrDefault(k => k.Id == id) ?? throw new IsKuraliHatasi("Not kalemi bulunamadı.");

    /// <summary>Optik cevaplarından, öğrencinin kitapçığının anahtarıyla ham puan (tam sayıya yuvarlanmış).</summary>
    private decimal HamPuanHesapla(SinavOptikKaydi optik, string kitapcik) =>
        PuanYuvarlama.TamSayiya(PuanlamaKurali.HamPuan(optik.Cevaplar, _anahtarlar.Single(a => a.Kitapcik == kitapcik).Sorular));

    private void NotlarDegisti(DateTimeOffset zaman)
    {
        NotDuzenlemeOnaylandi = false;
        Guncellendi(zaman);
    }

    private void NotDuzenlemeOlmali()
    {
        TaslakOlmali();
        if (!EslestirmeTamam)
        {
            throw new IsKuraliHatasi(AcikUclu ? "Önce not yükleme adımını tamamlayın." : "Önce veri eşleştirme adımını tamamlayın.");
        }
    }
}
