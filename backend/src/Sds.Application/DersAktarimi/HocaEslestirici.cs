using System.Globalization;
using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.DersAktarimi;

/// <summary>Kaynakta adı geçen ama bölümde tek bir kullanıcıyla eşleşmeyen hoca: hesabı e-postası gelmeden açılmaz.</summary>
/// <param name="AdSoyad">Unvansız, düzgün yazılmış ad ("Ayşe Yıldız").</param>
/// <param name="Neden">Neden eşleşmediği ("Bölümde bu adla kullanıcı yok").</param>
/// <param name="Dersler">Kaynakta bu hocanın göründüğü ders kodları.</param>
public record EpostaGerekenHoca(string AdSoyad, string? Unvan, string Neden, IReadOnlyList<string> Dersler);

/// <param name="Veri">Eşleşen hocalar e-postalarıyla personel ve atama olarak eklenmiş veri.</param>
/// <param name="EslesenHoca">Bölümdeki bir kullanıcıyla eşleşen farklı hoca sayısı.</param>
public record HocaEslestirmesi(DersVerisi Veri, IReadOnlyList<EpostaGerekenHoca> EpostaGerekenler, int EslesenHoca);

/// <summary>
/// E-postasız kaynaktaki (Bologna sitesi) hoca adlarını bölümün kullanıcılarıyla eşleştirir. Ad unvanlarından arındırılır ve Türkçe
/// harfler sadeleştirilerek (<see cref="HocaAdi.Anahtar"/>) karşılaştırılır. Bölümde bu adla tam bir kullanıcı varsa o kişi derse atanır
/// (bilgileri değiştirilmez); yoksa ya da birden çok varsa hoca "e-posta gerekli" listesine girer ve ona hesap açılmaz.
/// </summary>
public static class HocaEslestirici
{
    public const string BolumdeYok = "Bölümde bu adla kullanıcı yok";
    public const string BirdenCok = "Bölümde bu adla birden fazla kullanıcı var";

    public static HocaEslestirmesi Eslestir(DersVerisi veri, Guid bolumId, IReadOnlyList<MevcutKisi> kisiler)
    {
        if (veri.Hocalar is not { Count: > 0 } hocalar)
        {
            return new(veri, [], 0);
        }

        var bolumdekiler = kisiler.Where(k => k.BolumId == bolumId).ToLookup(k => HocaAdi.Anahtar(k.AdSoyad));
        var personel = new List<KaynakPersonel>(veri.Personel);
        var atamalar = new List<KaynakAtama>(veri.Atamalar);
        var gerekenler = new List<EpostaGerekenHoca>();
        var eslesen = 0;

        foreach (var grup in hocalar.GroupBy(h => HocaAdi.Anahtar(h.AdSoyad)).Where(g => g.Key.Length > 0))
        {
            var adaylar = bolumdekiler[grup.Key].ToList();
            if (adaylar.Count != 1)
            {
                var (unvan, ad) = HocaAdi.Ayristir(grup.First().AdSoyad);
                gerekenler.Add(new(ad, unvan, adaylar.Count == 0 ? BolumdeYok : BirdenCok, grup.Select(h => h.DersKodu).Distinct().ToList()));
                continue;
            }

            var m = adaylar[0];
            eslesen++;
            if (personel.All(p => p.Eposta != m.Eposta))
            {
                // Kişinin bilgileri sistemdeki gibi kalır; yalnız Öğretim Elemanı rolü yoksa eklenir.
                personel.Add(new KaynakPersonel(0, m.AdSoyad, m.Eposta, m.PersonelNo, m.Unvan, true, false));
            }

            foreach (var h in grup.DistinctBy(h => (h.DersKodu, h.Rol)))
            {
                atamalar.Add(new KaynakAtama(0, h.DersKodu, m.Eposta, h.Rol, m.AdSoyad));
            }
        }

        return new(veri with { Personel = personel, Atamalar = atamalar }, gerekenler.OrderBy(g => g.AdSoyad, StringComparer.Create(HocaAdi.Turkce, true)).ToList(), eslesen);
    }

    /// <summary>
    /// "Eksik e-postaları Excel ile tamamla" şablonunun verisi: dersler ve çıktılar dolu; eşleşen hocalar e-postalarıyla, eşleşmeyenler e-posta
    /// ve personel numarası boş olarak Personel ve DersAtamaları sayfalarında.
    /// </summary>
    public static DersVerisi SablonVerisi(HocaEslestirmesi e)
    {
        var personel = e.Veri.Personel.ToList();
        var atamalar = e.Veri.Atamalar.ToList();
        foreach (var h in e.EpostaGerekenler)
        {
            personel.Add(new KaynakPersonel(0, h.AdSoyad, string.Empty, string.Empty, h.Unvan, true, false));
            atamalar.AddRange(h.Dersler.Select(d => new KaynakAtama(0, d, string.Empty, AtamaRolu.OgretimElemani, h.AdSoyad)));
        }

        return e.Veri with
        {
            Personel = personel,
            Atamalar = atamalar.OrderBy(a => a.DersKodu, StringComparer.Ordinal).ThenBy(a => a.AdSoyad, StringComparer.Create(HocaAdi.Turkce, true)).ToList(),
        };
    }
}

/// <summary>Unvanlı hoca adlarının ayrıştırılması ("DOÇ.DR. ZEYNEP KAYA ÖZTÜRK" → "Doç. Dr." + "Zeynep Kaya Öztürk").</summary>
public static class HocaAdi
{
    internal static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Adın başındaki unvan sözcükleri (ASCII büyük harfe indirilmiş, noktasız).</summary>
    private static readonly HashSet<string> UnvanSozcukleri =
    [
        "PROF", "PROFESOR", "DOC", "DOCENT", "DR", "DOKTOR", "OGR", "OGRETIM", "UYESI", "UYE", "GOR", "GOREVLISI", "ELEMANI",
        "ARS", "ARASTIRMA", "YRD", "YARDIMCI", "OKT", "OKUTMAN", "UZM", "UZMAN",
    ];

    private static readonly Dictionary<string, string> Unvanlar = new()
    {
        ["PROF DR"] = "Prof. Dr.",
        ["DOC DR"] = "Doç. Dr.",
        ["YRD DOC DR"] = "Yrd. Doç. Dr.",
        ["DR OGRETIM UYESI"] = "Dr. Öğr. Üyesi",
        ["DR OGR UYESI"] = "Dr. Öğr. Üyesi",
        ["OGR GOR DR"] = "Öğr. Gör. Dr.",
        ["OGR GOR"] = "Öğr. Gör.",
        ["OGRETIM GOREVLISI"] = "Öğr. Gör.",
        ["ARS GOR DR"] = "Arş. Gör. Dr.",
        ["ARS GOR"] = "Arş. Gör.",
        ["ARASTIRMA GOREVLISI"] = "Arş. Gör.",
        ["OKT"] = "Okt.",
        ["UZM"] = "Uzm.",
        ["DR"] = "Dr.",
    };

    /// <summary>Unvanı ve düzgün yazılmış adı ayırır. Unvan tanınmazsa null döner (ad yine ayrılır).</summary>
    public static (string? Unvan, string AdSoyad) Ayristir(string? metin)
    {
        var parcalar = (metin ?? string.Empty).Replace(".", ". ", StringComparison.Ordinal)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var i = 0;
        while (i < parcalar.Length - 1 && UnvanSozcukleri.Contains(Sade(parcalar[i])))
        {
            i++;
        }

        var unvanAnahtari = string.Join(' ', parcalar.Take(i).Select(Sade));
        var ad = string.Join(' ', parcalar.Skip(i).Select(Buyuk));
        return (i == 0 ? null : Unvanlar.GetValueOrDefault(unvanAnahtari), ad);
    }

    /// <summary>Eşleştirme anahtarı: unvansız, Türkçe harfleri sadeleşmiş, büyük harf, tek boşluklu ("ZEYNEP KAYA OZTURK").</summary>
    public static string Anahtar(string? metin) => TurkceMetin.AsciiBuyukHarf(Ayristir(metin).AdSoyad);

    private static string Sade(string parca) => TurkceMetin.AsciiBuyukHarf(parca.TrimEnd('.'));

    /// <summary>Her sözcüğün ilk harfi büyük (Türkçe kurallarla): "YILDIZ" → "Yıldız", "İLKAY" → "İlkay".</summary>
    private static string Buyuk(string sozcuk)
    {
        var kucuk = sozcuk.ToLower(Turkce);
        return kucuk.Length == 0 ? kucuk : char.ToUpper(kucuk[0], Turkce) + kucuk[1..];
    }
}
