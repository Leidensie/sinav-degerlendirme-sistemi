namespace Sds.OrnekVeri;

/// <param name="Ad">Ad (ikinci ad dahil), OBİS'teki gibi ilk harfi büyük.</param>
/// <param name="Soyad">OBİS'teki gibi büyük harf.</param>
public record OrnekOgrenci(string No, string Ad, string Soyad, int Sube)
{
    public string AdSoyad => $"{Ad} {Soyad}";
}

/// <summary>Optik dosyasına yazılacak bir satırın ham içeriği.</summary>
/// <param name="No">Dosyaya yazılan numara (boş ya da hatalı olabilir).</param>
/// <param name="Cevaplar">Ham cevaplar: A–E, boşluk (boş), <c>*</c> (çift işaret), ara sıra küçük harf.</param>
/// <param name="Ogrenci">Satırın gerçek sahibi; cevap anahtarı satırında boş.</param>
public record OptikSatiri(string No, string AdSoyad, char Kitapcik, string Cevaplar, OrnekOgrenci? Ogrenci)
{
    public bool AnahtarSatiri => Ogrenci is null;
}

/// <summary>Üreticinin ürettiği tüm veri; dosyalar bundan yazılır, özet dosyası da bunu anlatır.</summary>
public class OrnekVeriSeti
{
    public required int Tohum { get; init; }
    public required int SoruSayisi { get; init; }
    public required IReadOnlyList<OrnekOgrenci> Ogrenciler { get; init; }

    /// <summary>A kitapçığının cevap anahtarı (A–E).</summary>
    public required string AnahtarA { get; init; }

    /// <summary>B kitapçığının cevap anahtarı; <c>AnahtarB[j] == AnahtarA[BdenAya[j]]</c>.</summary>
    public required string AnahtarB { get; init; }

    /// <summary>B kitapçığındaki j. sorunun (0 tabanlı) A kitapçığındaki karşılığı (0 tabanlı).</summary>
    public required IReadOnlyList<int> BdenAya { get; init; }

    /// <summary>Dosyadaki sırasıyla optik satırları (1. satır = indeks 0).</summary>
    public required IReadOnlyList<OptikSatiri> OptikSatirlari { get; init; }

    public required IReadOnlyList<OrnekOgrenci> Girmeyenler { get; init; }
    public required IReadOnlyList<OrnekOgrenci> NumarasiBosOlanlar { get; init; }
    public required OrnekOgrenci HataliNumarali { get; init; }
    public required string HataliNumara { get; init; }

    /// <summary>Numarasının bir hanesi okunamamış (boşluk) öğrenci.</summary>
    public required OrnekOgrenci OkunamayanHaneli { get; init; }

    public required string OkunamayanHaneliNumara { get; init; }
    public required IReadOnlyList<OrnekOgrenci> KucukHarfliCevaplilar { get; init; }

    /// <summary>Proje notu listesi; son satırın numarası sınıf listesinde yok.</summary>
    public required IReadOnlyList<(string No, string AdSoyad, int Not)> ProjeNotlari { get; init; }

    public required int AcikUcluSoruSayisi { get; init; }
    public required decimal AcikUcluSoruPuani { get; init; }

    /// <summary>Açık uçlu sınavda soru bazlı puanlar; girmeyenlerde boş.</summary>
    public required IReadOnlyDictionary<string, decimal[]?> AcikUcluPuanlar { get; init; }

    /// <summary>Açık uçlu listede "Toplam" sütunu bilerek yanlış yazılan öğrenci.</summary>
    public required OrnekOgrenci ToplamiHataliOgrenci { get; init; }

    public required IReadOnlyDictionary<string, decimal> Ganolar { get; init; }

    public int SatirNo(OrnekOgrenci ogrenci) =>
        OptikSatirlari.Select((s, i) => (s, i)).First(x => x.s.Ogrenci == ogrenci).i + 1;

    /// <summary>Kitapçığın cevap anahtarı satırının numarası (1 tabanlı).</summary>
    public int AnahtarSatirNo(char kitapcik = 'A') =>
        OptikSatirlari.Select((s, i) => (s, i)).First(x => x.s.AnahtarSatiri && x.s.Kitapcik == kitapcik).i + 1;

    public int AnahtarSatiriSayisi => OptikSatirlari.Count(s => s.AnahtarSatiri);

    /// <summary>Optikteki öğrenci satırı sayısı (anahtar satırları hariç).</summary>
    public int OgrenciSatiriSayisi => OptikSatirlari.Count - AnahtarSatiriSayisi;
}
