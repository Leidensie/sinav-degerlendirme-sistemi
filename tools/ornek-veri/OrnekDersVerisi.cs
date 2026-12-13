using Sds.Application.DersAktarimi;
using Sds.Domain.Dersler;

namespace Sds.OrnekVeri;

/// <summary>
/// Örnek dolu ders verisi şablonu (Bologna aktarımı, GEREKSINIMLER-v2 §7). Demo veritabanıyla birlikte denenince her durum görünür:
/// BIL301 ve MAT102 kredisiyle "değişen", BIL301'in iki çıktısı elle girilmiş metinlerle eşleşir, üçüncüsü yeni; demo hesapları "aynı",
/// dört yeni kişi için hesap açılır; Bahar dersleri, Bahar dönemi açılmamışsa "atlandı". Kişi adları uydurmadır, e-postalar örnek alan
/// adındadır (ornek.edu.tr).
/// </summary>
public static class OrnekDersVerisi
{
    public const string DosyaAdi = "ornek-ders-verisi.xlsx";

    public static DersVerisi Olustur()
    {
        var n = 2;
        KaynakDers D(string kod, string ad, int yy, Donem donem, OgretimTuru tur, decimal kredi, decimal akts) =>
            new(n++, kod, ad, yy, donem, tur, kredi, akts);
        var dersler = new List<KaynakDers>
        {
            D("BIL301", "Veri Yapıları ve Algoritmalar", 5, Donem.Guz, OgretimTuru.NormalOgretim, 3, 5),
            D("MAT102", "Ayrık Matematik", 1, Donem.Guz, OgretimTuru.NormalOgretim, 3, 5),
            D("BIL303", "İşletim Sistemleri", 5, Donem.Guz, OgretimTuru.NormalVeIkinciOgretim, 3, 5),
            D("BIL311", "Bilgisayar Ağları", 5, Donem.Guz, OgretimTuru.NormalOgretim, 3, 4),
            D("BIL401", "Yapay Zekâya Giriş", 7, Donem.Guz, OgretimTuru.NormalOgretim, 3, 5),
            D("BIL302", "Yazılım Mühendisliği", 6, Donem.Bahar, OgretimTuru.NormalOgretim, 3, 5),
            D("BIL304", "Veritabanı Yönetim Sistemleri", 6, Donem.Bahar, OgretimTuru.NormalOgretim, 3, 5),
        };

        (string Kod, string[] Metinler)[] ciktiMetinleri =
        [
            ("BIL301", [
                "Temel veri yapılarını (dizi, bağlı liste, yığın, kuyruk, ağaç) açıklar ve uygular",
                "Sıralama ve arama algoritmalarının zaman karmaşıklığını analiz eder",
                "Graf veri yapısını ve temel graf algoritmalarını uygular",
            ]),
            ("MAT102", [
                "Önermeler mantığı ve ispat yöntemlerini kullanır",
                "Kümeler, bağıntılar ve fonksiyonlarla ilgili problemleri çözer",
                "Sayma yöntemlerini ve yineleme bağıntılarını uygular",
            ]),
            ("BIL303", [
                "İşletim sisteminin temel bileşenlerini ve görevlerini açıklar",
                "Süreç zamanlama ve eş zamanlılık problemlerini çözer",
                "Bellek yönetimi ve sanal bellek tekniklerini karşılaştırır",
            ]),
            ("BIL311", [
                "Katmanlı ağ mimarisini ve protokollerin görevlerini açıklar",
                "IP adresleme ve alt ağ hesaplarını yapar",
            ]),
            ("BIL401", [
                "Arama tabanlı problem çözme yöntemlerini uygular",
                "Bilgi gösterimi ve çıkarım yöntemlerini açıklar",
                "Temel makine öğrenmesi algoritmalarını uygular",
            ]),
            ("BIL302", [
                "Yazılım geliştirme süreç modellerini karşılaştırır",
                "Gereksinim analizi yapar ve UML diyagramlarıyla modeller",
            ]),
            ("BIL304", [
                "İlişkisel veri modelini ve normalizasyonu açıklar",
                "SQL ile veri tanımlama ve sorgulama yapar",
            ]),
        ];
        n = 2;
        var ciktilar = ciktiMetinleri.SelectMany(d => d.Metinler.Select((m, i) => new KaynakCikti(n++, d.Kod, i + 1, m))).ToList();

        n = 2;
        KaynakPersonel P(string ad, string eposta, string no, string unvan, bool oe, bool y) => new(n++, ad, eposta, no, unvan, oe, y);
        var personel = new List<KaynakPersonel>
        {
            P("Demo Öğretim Elemanı", "hoca@selcuk.edu.tr", "10003", "Dr. Öğr. Üyesi", true, false),
            P("Demo Öğretim Elemanı 2", "hoca2@selcuk.edu.tr", "10004", "Doç. Dr.", true, false),
            P("Demo Yardımcı", "yardimci@selcuk.edu.tr", "10005", "Arş. Gör.", false, true),
            P("Elif Şahin", "elif.sahin@ornek.edu.tr", "20011", "Dr. Öğr. Üyesi", true, false),
            P("Murat Demir", "murat.demir@ornek.edu.tr", "20012", "Prof. Dr.", true, false),
            P("Zeynep Arslan", "zeynep.arslan@ornek.edu.tr", "20013", "Arş. Gör.", false, true),
            P("Emre Koç", "emre.koc@ornek.edu.tr", "20014", "Öğr. Gör.", true, true),
        };

        n = 2;
        KaynakAtama A(string kod, string eposta, AtamaRolu rol) => new(n++, kod, eposta, rol);
        var atamalar = new List<KaynakAtama>
        {
            A("BIL301", "hoca@selcuk.edu.tr", AtamaRolu.OgretimElemani),
            A("BIL301", "yardimci@selcuk.edu.tr", AtamaRolu.Yardimci),
            A("MAT102", "hoca@selcuk.edu.tr", AtamaRolu.OgretimElemani),
            A("BIL303", "elif.sahin@ornek.edu.tr", AtamaRolu.OgretimElemani),
            A("BIL303", "zeynep.arslan@ornek.edu.tr", AtamaRolu.Yardimci),
            A("BIL311", "murat.demir@ornek.edu.tr", AtamaRolu.OgretimElemani),
            A("BIL311", "emre.koc@ornek.edu.tr", AtamaRolu.Yardimci),
            A("BIL401", "hoca2@selcuk.edu.tr", AtamaRolu.OgretimElemani),
            A("BIL401", "emre.koc@ornek.edu.tr", AtamaRolu.OgretimElemani),
            A("BIL302", "elif.sahin@ornek.edu.tr", AtamaRolu.OgretimElemani),
            A("BIL304", "murat.demir@ornek.edu.tr", AtamaRolu.OgretimElemani),
        };

        return new DersVerisi(dersler, ciktilar, personel, atamalar, []);
    }
}
