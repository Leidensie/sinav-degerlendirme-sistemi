using System.Globalization;
using ClosedXML.Excel;
using Sds.Application.DersAktarimi;
using Sds.Application.Ortak;
using Sds.Application.Raporlama;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Infrastructure.Raporlar;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>
/// Bologna verisinin Excel şablonu (GEREKSINIMLER-v2 §7): Dersler, ÖğrenmeÇıktıları, Personel ve DersAtamaları sayfaları. Sayfa ve sütun adları
/// büyük/küçük harf, Türkçe karakter ve boşluktan bağımsız aranır; sütun sırası serbesttir. Gerçek Bologna biçimi gelince
/// <see cref="IDersVeriKaynagi"/>'nin yeni bir uygulaması yazılır, bu sınıf şablon olarak kalabilir.
/// </summary>
public class ExcelDersVeriKaynagi : IDersVeriKaynagi, IDersVeriSablonu
{
    public const string SablonDosyaAdi = "Ders_Verisi_Aktarim_Sablonu.xlsx";
    private const int EnFazlaSatir = 5000;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly Sutun[] DersSutunlari =
    [
        new("Ders Kodu", true, "Örn. BIL301. Aynı dönemde bir kez.", "DERSKODU", "KOD"),
        new("Ders Adı", true, "En fazla 200 karakter.", "DERSADI", "AD"),
        new("Yarıyıl", false, "Müfredattaki yarıyıl (1–12). Sınıf buradan hesaplanır: 1–2 → 1. sınıf, 3–4 → 2. sınıf...", "YARIYIL", "YY"),
        new("Dönem", true, "Güz ya da Bahar. Ders seçilen akademik yılın bu dönemine açılır.", "DONEM"),
        new("Öğretim Türü", false, "NÖ, İÖ ya da NÖ+İÖ (boş bırakılabilir).", "OGRETIMTURU", "TUR"),
        new("Kredi", false, "Ulusal kredi (0–60).", "KREDI"),
        new("AKTS", false, "AKTS kredisi (0–60).", "AKTS", "ECTS"),
    ];

    private static readonly Sutun[] CiktiSutunlari =
    [
        new("Ders Kodu", true, "\"Dersler\" sayfasındaki kodlardan biri.", "DERSKODU", "KOD"),
        new("Sıra", true, "Çıktının dersteki sırası (1, 2, 3...). Aynı sıradaki çıktının metni değişirse güncellenir.", "SIRA", "NO"),
        new("Öğrenme Çıktısı", true, "Çıktının metni (en fazla 1000 karakter).", "OGRENMECIKTISI", "CIKTI", "METIN", "ACIKLAMA"),
    ];

    private static readonly Sutun[] PersonelSutunlari =
    [
        new("Ad Soyad", true, "Unvansız ad soyad.", "ADSOYAD", "ADISOYADI"),
        new("E-posta", true, "Kurumsal e-posta; giriş adı olur.", "EPOSTA", "EMAIL", "MAIL"),
        new("Personel No", true, "Yalnız harf ve rakam.", "PERSONELNO", "SICILNO"),
        new("Unvan", false, "Örn. Dr. Öğr. Üyesi, Arş. Gör.", "UNVAN", "UNVANI"),
        new("Rol", true, "Öğretim Elemanı, Yardımcı ya da ikisi (\"Öğretim Elemanı, Yardımcı\").", "ROL", "ROLU"),
    ];

    private static readonly Sutun[] AtamaSutunlari =
    [
        new("Ders Kodu", true, "\"Dersler\" sayfasındaki kodlardan biri.", "DERSKODU", "KOD"),
        new("E-posta", true, "\"Personel\" sayfasındaki ya da sistemde kayıtlı bir kişi. Hücre boşsa kişi \"Ad Soyad\"ından \"Personel\" sayfasında aranır.", "EPOSTA", "EMAIL", "MAIL"),
        new("Rol", true, "Öğretim Elemanı ya da Yardımcı.", "ROL", "ROLU"),
        new("Ad Soyad", false, "Bilgi için. E-posta boşsa kişi bu adla \"Personel\" sayfasında aranır ve oradaki e-posta kullanılır.", "ADSOYAD", "ADISOYADI"),
    ];

    public string Kod => DersVeriKaynaklari.Excel;

    public string Ad => "Excel şablonu";

    public async Task<DersVerisi> OkuAsync(DersKaynagiIstegi istek, IProgress<KaynakIlerlemesi>? ilerleme = null, CancellationToken ct = default)
    {
        var icerik = istek.Icerik ?? throw new IsKuraliHatasi("Dosya seçilmedi.");
        var sayfalar = await ExcelOkuma.AcAsync(icerik, ct)
            ?? throw new IsKuraliHatasi(ExcelOkuma.AcilamadiMesaji);
        var hatalar = new List<AktarimHatasi>();

        var dersler = Oku(sayfalar, ExcelSayfalari.Dersler, DersSutunlari, hatalar, Ders);
        var ciktilar = Oku(sayfalar, ExcelSayfalari.Ciktilar, CiktiSutunlari, hatalar, Cikti);
        var personel = Oku(sayfalar, ExcelSayfalari.Personel, PersonelSutunlari, hatalar, Personel);
        var atamalar = AdlaEpostaBul(Oku(sayfalar, ExcelSayfalari.Atamalar, AtamaSutunlari, hatalar, Atama), personel, hatalar);

        Tekrar(dersler, d => (d.Kod, d.Donem), d => $"{d.Kod} ({AktarimKarsilastirici.DonemAdi(d.Donem)}) birden fazla satırda var.", ExcelSayfalari.Dersler, d => d.Satir, hatalar);
        Tekrar(ciktilar, c => (c.DersKodu, c.Sira), c => $"{c.DersKodu} dersinin {c.Sira}. çıktısı birden fazla satırda var.", ExcelSayfalari.Ciktilar, c => c.Satir, hatalar);
        Tekrar(personel, p => p.Eposta, p => $"{p.Eposta} birden fazla satırda var.", ExcelSayfalari.Personel, p => p.Satir, hatalar);
        Tekrar(atamalar, a => (a.DersKodu, a.Eposta, a.Rol), a => "Aynı atama birden fazla satırda var.", ExcelSayfalari.Atamalar, a => a.Satir, hatalar);
        if (dersler.Count == 0 && !hatalar.Any(h => h.Sayfa == ExcelSayfalari.Dersler))
        {
            hatalar.Add(new AktarimHatasi(ExcelSayfalari.Dersler, 0, "\"Dersler\" sayfasında hiç ders yok."));
        }

        return new DersVerisi(dersler, ciktilar, personel, atamalar, hatalar.OrderBy(h => h.Sayfa == ExcelSayfalari.Dersler ? 0 : 1).ToList());
    }

    public RaporDosyasi Sablon() => Yaz(null);

    public RaporDosyasi Doldurulmus(DersVerisi veri, string dosyaAdi) => Yaz(veri, dosyaAdi);

    /// <summary>
    /// E-postası boş atama satırları: kişi "Ad Soyad"ından "Personel" sayfasında (unvan ve Türkçe harf farkı gözetmeden) aranır; tek kişi bulunursa
    /// onun e-postası kullanılır. Böylece "eksik e-postaları tamamla" şablonunda e-posta yalnız Personel sayfasına yazılır.
    /// </summary>
    private static List<KaynakAtama> AdlaEpostaBul(List<KaynakAtama> atamalar, List<KaynakPersonel> personel, List<AktarimHatasi> hatalar)
    {
        var adlar = personel.ToLookup(p => HocaAdi.Anahtar(p.AdSoyad));
        var sonuc = new List<KaynakAtama>();
        foreach (var a in atamalar)
        {
            if (a.Eposta.Length > 0)
            {
                sonuc.Add(a);
                continue;
            }

            var adaylar = adlar[HocaAdi.Anahtar(a.AdSoyad)].ToList();
            if (adaylar.Count == 1)
            {
                sonuc.Add(a with { Eposta = adaylar[0].Eposta });
                continue;
            }

            hatalar.Add(new AktarimHatasi(ExcelSayfalari.Atamalar, a.Satir, adaylar.Count == 0
                ? $"\"{a.AdSoyad}\" \"{ExcelSayfalari.Personel}\" sayfasında yok (ya da e-postası boş olduğu için okunamadı); e-postasını yazın."
                : $"\"{a.AdSoyad}\" adıyla \"{ExcelSayfalari.Personel}\" sayfasında birden fazla kişi var; e-postayı yazın."));
        }

        return sonuc;
    }

    /// <summary>Şablonu yazar; <paramref name="ornek"/> verilirse satırlar doldurulur (örnek dolu şablon, Bologna'dan okunan veri).</summary>
    public static RaporDosyasi Yaz(DersVerisi? ornek, string dosyaAdi = SablonDosyaAdi)
    {
        using var kitap = new XLWorkbook();
        Aciklama(kitap.AddWorksheet("Açıklama"));
        var dersler = SayfaYaz(kitap, ExcelSayfalari.Dersler, DersSutunlari);
        var ciktilar = SayfaYaz(kitap, ExcelSayfalari.Ciktilar, CiktiSutunlari);
        var personel = SayfaYaz(kitap, ExcelSayfalari.Personel, PersonelSutunlari);
        var atamalar = SayfaYaz(kitap, ExcelSayfalari.Atamalar, AtamaSutunlari);
        Liste(dersler, 4, "Güz,Bahar");
        Liste(dersler, 5, "NÖ,İÖ,NÖ+İÖ");
        Liste(personel, 5, "Öğretim Elemanı,Yardımcı,\"Öğretim Elemanı, Yardımcı\"");
        Liste(atamalar, 3, "Öğretim Elemanı,Yardımcı");

        if (ornek is not null)
        {
            Doldur(dersler, ornek.Dersler, d => [d.Kod, d.Ad, d.Yariyil, AktarimKarsilastirici.DonemAdi(d.Donem), d.OgretimTuru is null ? null : AktarimKarsilastirici.TurAdi(d.OgretimTuru), d.Kredi, d.Akts]);
            Doldur(ciktilar, ornek.Ciktilar, c => [c.DersKodu, c.Sira, c.Metin]);
            Doldur(personel, ornek.Personel, p => [p.AdSoyad, p.Eposta.Length == 0 ? null : p.Eposta, p.PersonelNo.Length == 0 ? null : p.PersonelNo, p.Unvan, string.Join(", ", new[] { p.OgretimElemani ? "Öğretim Elemanı" : null, p.Yardimci ? "Yardımcı" : null }.OfType<string>())]);
            Doldur(atamalar, ornek.Atamalar, a => [a.DersKodu, a.Eposta.Length == 0 ? null : a.Eposta, AktarimKarsilastirici.RolAdi(a.Rol), a.AdSoyad]);
        }

        foreach (var s in kitap.Worksheets.Skip(1))
        {
            s.Columns().AdjustToContents(1, 60);
            s.SheetView.FreezeRows(1);
        }

        ciktilar.Column(3).Width = 90;
        return RaporYardimcisi.Kaydet(kitap, dosyaAdi);
    }

    private static void Aciklama(IXLWorksheet s)
    {
        string[] satirlar =
        [
            "Ders Verisi Aktarım Şablonu (Bologna)",
            string.Empty,
            "Bu dosya bölümün derslerini, öğrenme çıktılarını, öğretim elemanlarını ve ders atamalarını sisteme toplu aktarmak içindir.",
            "Doldurduktan sonra Bölüm Yönetimi › Dersler › \"Bologna'dan Ders Verisi Aktar\" ekranından yükleyin.",
            "Yükleme hiçbir şeyi hemen değiştirmez: önce sistemle karşılaştırma gösterilir, siz onaylayınca uygulanır.",
            string.Empty,
            "Sayfalar",
            "Dersler: ders kodu, adı, yarıyılı, dönemi (Güz/Bahar), öğretim türü, kredi ve AKTS.",
            "ÖğrenmeÇıktıları: her dersin çıktıları, sırasıyla. Aynı sıradaki çıktının metni değişirse güncellenir; eski sınav raporları değişmez.",
            "Personel: öğretim elemanı ve yardımcılar. Sistemde hesabı olmayanlara hesap açılır, geçici şifreleri tek seferlik bir Excel'de verilir.",
            "DersAtamaları: hangi derse kim, hangi rolle atanacak. E-posta boş bırakılırsa kişi \"Ad Soyad\"ından Personel sayfasında aranır.",
            "Bologna'dan gelen dosyada e-postası bilinmeyen hocaların E-posta ve Personel No hücreleri boştur: Personel sayfasında doldurun (aktarmak istemediğiniz hocanın satırlarını silin).",
            string.Empty,
            "Kurallar",
            "Başlık satırı (1. satır) değiştirilmemelidir; sütun sırası değişebilir.",
            "Aktarım hiçbir şeyi silmez: sistemde olup dosyada olmayan ders, çıktı, kişi ve atamalar yalnız bilgi olarak gösterilir.",
            "Dersler, seçilen akademik yılın Güz ya da Bahar dönemine açılır. Dönem Dekanlık tarafından açılmış olmalıdır.",
            "Başka bir bölüme kayıtlı bir e-posta bu dosyayla değiştirilemez.",
        ];
        for (var i = 0; i < satirlar.Length; i++)
        {
            s.Cell(i + 1, 1).Value = satirlar[i];
        }

        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(1, 1).Style.Font.FontSize = 14;
        s.Cell(7, 1).Style.Font.Bold = true;
        s.Cell(14, 1).Style.Font.Bold = true;
        s.Column(1).Width = 130;
    }

    private static IXLWorksheet SayfaYaz(XLWorkbook kitap, string ad, Sutun[] sutunlar)
    {
        var s = kitap.AddWorksheet(ad);
        for (var i = 0; i < sutunlar.Length; i++)
        {
            var hucre = s.Cell(1, i + 1);
            hucre.Value = sutunlar[i].Baslik;
            hucre.CreateComment().AddText((sutunlar[i].Zorunlu ? "Zorunlu. " : "İsteğe bağlı. ") + sutunlar[i].Aciklama);
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), sutunlar.Length);
        return s;
    }

    private static void Liste(IXLWorksheet s, int sutun, string degerler) =>
        s.Range(2, sutun, EnFazlaSatir, sutun).CreateDataValidation().List($"\"{degerler}\"");

    private static void Doldur<T>(IXLWorksheet s, IEnumerable<T> satirlar, Func<T, object?[]> degerler)
    {
        var r = 2;
        foreach (var satir in satirlar)
        {
            var d = degerler(satir);
            for (var c = 0; c < d.Length; c++)
            {
                s.Cell(r, c + 1).Value = d[c] switch
                {
                    null => Blank.Value,
                    int i => i,
                    decimal m => m,
                    var x => x.ToString(),
                };
            }

            r++;
        }
    }

    private static List<T> Oku<T>(
        IReadOnlyList<TabloSayfasi> sayfalar, string sayfaAdi, Sutun[] sutunlar, List<AktarimHatasi> hatalar,
        Func<SatirOkuyucu, T> donustur)
    {
        var aranan = BaslikMetni.Normallestir(sayfaAdi);
        var sayfa = sayfalar.FirstOrDefault(s => BaslikMetni.Normallestir(s.Ad) == aranan);
        if (sayfa is null)
        {
            hatalar.Add(new AktarimHatasi(sayfaAdi, 0, $"\"{sayfaAdi}\" sayfası bulunamadı. Şablonu indirip onun üzerinde çalışın."));
            return [];
        }

        var basliklar = new Dictionary<int, string>();
        for (var c = 1; c <= sayfa.SonSutun; c++)
        {
            basliklar[c] = BaslikMetni.Normallestir(ExcelOkuma.Metin(sayfa[1, c]));
        }

        var yer = new Dictionary<string, int>();
        foreach (var s in sutunlar)
        {
            if (ExcelOkuma.SutunBul(basliklar, s.Adlar) is { } no)
            {
                yer[s.Baslik] = no;
            }
            else if (s.Zorunlu)
            {
                hatalar.Add(new AktarimHatasi(sayfaAdi, 1, $"\"{s.Baslik}\" sütunu bulunamadı."));
            }
        }

        if (sutunlar.Any(s => s.Zorunlu && !yer.ContainsKey(s.Baslik)))
        {
            return [];
        }

        var sonuc = new List<T>();
        for (var r = 2; r <= Math.Min(sayfa.SonSatir, EnFazlaSatir); r++)
        {
            var okuyucu = new SatirOkuyucu(sayfa, r, yer);
            if (okuyucu.Bos)
            {
                continue;
            }

            try
            {
                sonuc.Add(donustur(okuyucu));
            }
            catch (IsKuraliHatasi e)
            {
                hatalar.Add(new AktarimHatasi(sayfaAdi, r, e.Message));
            }
        }

        if (sayfa.SonSatir > EnFazlaSatir)
        {
            hatalar.Add(new AktarimHatasi(sayfaAdi, EnFazlaSatir + 1, $"En fazla {EnFazlaSatir - 1} satır okunur."));
        }

        return sonuc;
    }

    private static KaynakDers Ders(SatirOkuyucu s)
    {
        var kod = DersKodu.Dogrula(s.Metin("Ders Kodu"));
        var ad = s.Zorunlu("Ders Adı");
        if (ad.Length > Domain.Dersler.Ders.AdEnUzun)
        {
            throw new IsKuraliHatasi($"Ders adı en fazla {Domain.Dersler.Ders.AdEnUzun} karakter olabilir.");
        }

        var yariyil = s.Tamsayi("Yarıyıl", 1, 12);
        var donem = BaslikMetni.Normallestir(s.Zorunlu("Dönem")) switch
        {
            var d when d.StartsWith("GUZ", StringComparison.Ordinal) => Donem.Guz,
            var d when d.StartsWith("BAHAR", StringComparison.Ordinal) => Donem.Bahar,
            _ => throw new IsKuraliHatasi("Dönem \"Güz\" ya da \"Bahar\" olmalıdır."),
        };
        var tur = BaslikMetni.Normallestir(s.Metin("Öğretim Türü")) switch
        {
            "" => (OgretimTuru?)null,
            "NO" or "NORMALOGRETIM" or "N" => OgretimTuru.NormalOgretim,
            "IO" or "IKINCIOGRETIM" or "I" => OgretimTuru.IkinciOgretim,
            "NOIO" or "NORMALVEIKINCIOGRETIM" => OgretimTuru.NormalVeIkinciOgretim,
            _ => throw new IsKuraliHatasi("Öğretim türü NÖ, İÖ ya da NÖ+İÖ olmalıdır."),
        };
        return new KaynakDers(s.No, kod, ad, yariyil, donem, tur, s.Ondalik("Kredi"), s.Ondalik("AKTS"));
    }

    private static KaynakCikti Cikti(SatirOkuyucu s) =>
        new(s.No, DersKodu.Dogrula(s.Metin("Ders Kodu")), s.Tamsayi("Sıra", 1, 100) ?? throw new IsKuraliHatasi("\"Sıra\" boş olamaz."),
            CiktiMetni.Denetle(s.Metin("Öğrenme Çıktısı")));

    private static KaynakPersonel Personel(SatirOkuyucu s)
    {
        var ad = s.Zorunlu("Ad Soyad");
        if (ad.Length > 100)
        {
            throw new IsKuraliHatasi("Ad soyad en fazla 100 karakter olabilir.");
        }

        var eposta = EpostaKurali.Normallestir(s.Zorunlu("E-posta"));
        var no = s.Zorunlu("Personel No");
        if (no.Length > 20 || !no.All(char.IsLetterOrDigit))
        {
            throw new IsKuraliHatasi("Personel numarası yalnız harf ve rakam içerir (en fazla 20 karakter).");
        }

        var (oe, y) = Roller(s.Zorunlu("Rol"));
        var unvan = s.Metin("Unvan");
        return new KaynakPersonel(s.No, ad, eposta, no, unvan.Length == 0 ? null : unvan, oe, y);
    }

    private static KaynakAtama Atama(SatirOkuyucu s)
    {
        var (oe, y) = Roller(s.Zorunlu("Rol"));
        if (oe == y)
        {
            throw new IsKuraliHatasi("Atamada rol tek olmalıdır: Öğretim Elemanı ya da Yardımcı.");
        }

        var eposta = s.Metin("E-posta");
        var ad = s.Metin("Ad Soyad");
        if (eposta.Length == 0 && ad.Length == 0)
        {
            throw new IsKuraliHatasi("\"E-posta\" boş olamaz (ya da kişinin \"Ad Soyad\"ını yazın).");
        }

        return new KaynakAtama(s.No, DersKodu.Dogrula(s.Metin("Ders Kodu")), eposta.Length == 0 ? string.Empty : EpostaKurali.Normallestir(eposta),
            oe ? AtamaRolu.OgretimElemani : AtamaRolu.Yardimci, ad.Length == 0 ? null : ad);
    }

    /// <summary>"Öğretim Elemanı", "Yardımcı", "Yardımcı Öğretim Elemanı", "Öğretim Elemanı, Yardımcı"...</summary>
    private static (bool OgretimElemani, bool Yardimci) Roller(string metin)
    {
        bool oe = false, y = false;
        foreach (var parca in metin.Split(new[] { ',', ';', '/', '+', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var n = BaslikMetni.Normallestir(parca);
            if (n.StartsWith("YARDIMCI", StringComparison.Ordinal) || n is "AG" or "ARASTIRMAGOREVLISI")
            {
                y = true;
            }
            else if (n.Contains("OGRETIM", StringComparison.Ordinal) || n is "OE" or "EGITMEN")
            {
                oe = true;
            }
            else if (n.Length > 0)
            {
                throw new IsKuraliHatasi($"Rol \"{parca}\" anlaşılamadı; Öğretim Elemanı ya da Yardımcı yazın.");
            }
        }

        return oe || y ? (oe, y) : throw new IsKuraliHatasi("Rol boş olamaz.");
    }

    private static void Tekrar<T, TAnahtar>(
        List<T> liste, Func<T, TAnahtar> anahtar, Func<T, string> mesaj, string sayfa, Func<T, int> satir, List<AktarimHatasi> hatalar)
    {
        foreach (var grup in liste.GroupBy(anahtar).Where(g => g.Count() > 1))
        {
            foreach (var x in grup.Skip(1))
            {
                hatalar.Add(new AktarimHatasi(sayfa, satir(x), mesaj(x)));
                liste.Remove(x);
            }
        }
    }

    private sealed record Sutun(string Baslik, bool Zorunlu, string Aciklama, params string[] Adlar);

    private sealed class SatirOkuyucu(TabloSayfasi sayfa, int satir, IReadOnlyDictionary<string, int> yer)
    {
        public int No => satir;

        public bool Bos => yer.Values.All(c => ExcelOkuma.Metin(sayfa[satir, c]).Trim().Length == 0);

        public string Metin(string sutun) => yer.TryGetValue(sutun, out var c) ? ExcelOkuma.Metin(sayfa[satir, c]).Trim() : string.Empty;

        public string Zorunlu(string sutun)
        {
            var m = Metin(sutun);
            return m.Length > 0 ? m : throw new IsKuraliHatasi($"\"{sutun}\" boş olamaz.");
        }

        public int? Tamsayi(string sutun, int enKucuk, int enBuyuk)
        {
            var d = Ondalik(sutun, enKucuk, enBuyuk);
            return d is null ? null : d == Math.Floor(d.Value) ? (int)d.Value : throw new IsKuraliHatasi($"\"{sutun}\" tam sayı olmalıdır.");
        }

        public decimal? Ondalik(string sutun, decimal enKucuk = 0, decimal enBuyuk = Domain.Dersler.Ders.KrediEnBuyuk)
        {
            if (!yer.TryGetValue(sutun, out var c))
            {
                return null;
            }

            if (!ExcelOkuma.SayiOku(sayfa[satir, c], out var sayi))
            {
                throw new IsKuraliHatasi($"\"{sutun}\" sayı olmalıdır.");
            }

            return sayi is null ? null
                : sayi < enKucuk || sayi > enBuyuk
                    ? throw new IsKuraliHatasi($"\"{sutun}\" {enKucuk.ToString(Turkce)} ile {enBuyuk.ToString(Turkce)} arasında olmalıdır.")
                    : sayi;
        }
    }
}
