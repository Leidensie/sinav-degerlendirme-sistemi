namespace Sds.Domain.Ogrenciler;

/// <param name="DosyaSira">Kaçıncı sınıf listesi dosyası (1 ya da 2).</param>
public record ListeKaydi(Guid Id, int DosyaSira, int SatirNo, string OgrenciNo, string AdSoyad);

/// <summary>
/// İki şubenin sınıf listesi birleştirilirken aynı numaranın tekrarı (GEREKSINIMLER §7.1, karar verildi):
/// ad da aynıysa tek kayıt sayılır (ilk dosyadaki) ve uyarı verilir; ad farklıysa hata verilir ve o numaralı kayıtların hiçbiri alınmaz.
/// Her dosyanın kendi içindeki tekrarlar okuyucuda zaten elenmiştir.
/// </summary>
public static class ListeBirlestirme
{
    public record Sonuc(IReadOnlyList<ListeKaydi> Kayitlar, IReadOnlyList<DosyaMesaji> Hatalar, IReadOnlyList<DosyaMesaji> Uyarilar);

    public static Sonuc Birlestir(IEnumerable<ListeKaydi> kayitlar)
    {
        var dahil = new List<ListeKaydi>();
        var hatalar = new List<DosyaMesaji>();
        var uyarilar = new List<DosyaMesaji>();

        foreach (var grup in kayitlar.OrderBy(k => k.DosyaSira).ThenBy(k => k.SatirNo).GroupBy(k => k.OgrenciNo, StringComparer.Ordinal))
        {
            var ilk = grup.First();
            var digerleri = grup.Skip(1).ToList();
            if (digerleri.Count == 0)
            {
                dahil.Add(ilk);
            }
            else if (digerleri.All(d => AdSoyadKurali.AyniMi(ilk.AdSoyad, d.AdSoyad)))
            {
                dahil.Add(ilk);
                uyarilar.Add(new DosyaMesaji(null,
                    $"{ilk.OgrenciNo} numarası iki sınıf listesinde de var (aynı öğrenci: {ilk.AdSoyad}); tek kayıt sayıldı."));
            }
            else
            {
                var yerler = string.Join(" / ", grup.Select(k => $"{k.DosyaSira}. liste {k.SatirNo}. satır '{k.AdSoyad}'"));
                hatalar.Add(new DosyaMesaji(null,
                    $"{ilk.OgrenciNo} numarası iki sınıf listesinde farklı adlarla geçiyor ({yerler}). Bu numaralı kayıtlar alınmadı."));
            }
        }

        return new Sonuc(dahil, hatalar, uyarilar);
    }
}
