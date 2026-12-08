namespace Sds.Domain.Optik;

/// <summary>
/// Optik okuyucu .txt satırındaki alanların yerleri (GEREKSINIMLER §7.1). Değerler yönetici ayarından
/// (<c>SistemAyari</c>) gelir; <see cref="Varsayilan"/> yalnızca ilk kurulumda yazılan başlangıç değeridir.
/// </summary>
/// <param name="CevapBitis">Boşsa cevaplar satır sonuna kadar okunur.</param>
public record OptikFormatAyari(
    AlanAraligi OgrenciNo,
    AlanAraligi AdSoyad,
    AlanAraligi Kitapcik,
    AlanAraligi? SinavTuru,
    int CevapBaslangic,
    int? CevapBitis)
{
    /// <summary>
    /// Selçuk optik okuyucusunun gerçek çıktısına göre: no 0–8, sınav türü 18, kitapçık 20, ad soyad 21–41, cevaplar 42'den satır sonuna.
    /// Cevap alanı sınırsızdır (formda 100 soruluk yer var); satır sonundaki boşluklar kırpılır, soru sayısı dosyadan önerilir.
    /// </summary>
    public static readonly OptikFormatAyari Varsayilan = new(
        OgrenciNo: new AlanAraligi(0, 8),
        AdSoyad: new AlanAraligi(21, 41),
        Kitapcik: new AlanAraligi(20, 20),
        SinavTuru: new AlanAraligi(18, 18),
        CevapBaslangic: 42,
        CevapBitis: null);

    /// <summary>Aşama 2'de kullanılan (gerçek dosya gelmeden önceki) varsayılan; veritabanında hâlâ bu duruyorsa yenisiyle değiştirilir.</summary>
    public static readonly OptikFormatAyari EskiVarsayilan = new(
        OgrenciNo: new AlanAraligi(0, 8),
        AdSoyad: new AlanAraligi(10, 30),
        Kitapcik: new AlanAraligi(31, 31),
        SinavTuru: new AlanAraligi(9, 9),
        CevapBaslangic: 32,
        CevapBitis: null);

    /// <summary>Cevap alanı sınırlıysa soru sayısı odur; sınırsızsa dosyadan önerilir.</summary>
    public int? SabitSoruSayisi => CevapBitis - CevapBaslangic + 1;

    /// <summary>Ayarın kurallara uymayan yönlerini döner; boş liste = geçerli.</summary>
    public IReadOnlyList<string> Dogrula()
    {
        var hatalar = new List<string>();
        var alanlar = new List<(string Ad, AlanAraligi Aralik)>
        {
            ("Öğrenci No", OgrenciNo),
            ("Ad Soyad", AdSoyad),
            ("Kitapçık", Kitapcik),
        };
        if (SinavTuru is not null)
        {
            alanlar.Add(("Sınav Türü", SinavTuru));
        }

        foreach (var (ad, aralik) in alanlar)
        {
            AraligiDogrula(ad, aralik.Baslangic, aralik.Bitis, hatalar);
        }

        AraligiDogrula("Cevaplar", CevapBaslangic, CevapBitis ?? CevapBaslangic, hatalar);
        if (hatalar.Count > 0)
        {
            return hatalar;
        }

        alanlar.Add(("Cevaplar", new AlanAraligi(CevapBaslangic, CevapBitis ?? int.MaxValue)));
        for (var i = 0; i < alanlar.Count; i++)
        {
            for (var j = i + 1; j < alanlar.Count; j++)
            {
                if (alanlar[i].Aralik.Kesisir(alanlar[j].Aralik))
                {
                    hatalar.Add($"'{alanlar[i].Ad}' ve '{alanlar[j].Ad}' alanları çakışıyor.");
                }
            }
        }

        return hatalar;
    }

    private static void AraligiDogrula(string ad, int baslangic, int bitis, List<string> hatalar)
    {
        if (baslangic < 0)
        {
            hatalar.Add($"'{ad}' alanının başlangıcı 0 veya daha büyük olmalıdır.");
        }
        else if (bitis < baslangic)
        {
            hatalar.Add($"'{ad}' alanının bitişi başlangıcından küçük olamaz.");
        }
    }
}
