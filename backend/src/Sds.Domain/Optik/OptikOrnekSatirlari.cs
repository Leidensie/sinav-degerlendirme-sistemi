namespace Sds.Domain.Optik;

/// <summary>
/// Optik Form Ayarları'ndaki canlı önizleme için örnek satırlar: Selçuk optik okuyucusunun gerçek çıktısıyla aynı düzende
/// (no 0–8, sınav türü 18, kitapçık 20, ad 21–41, cevaplar 42'den; satır 142 karaktere boşlukla doldurulur) ama sahte verili.
/// Gerçek öğrenci verisi koda girmez.
/// </summary>
public static class OptikOrnekSatirlari
{
    public const int SatirUzunlugu = 142;

    public static readonly IReadOnlyList<string> Satirlar =
    [
        Satir("000000000", " ", "A", string.Empty, "ACBDEEDCBAABCDECBADEEACDB"),
        Satir("233301014", "1", "A", "ÖRNEK ÖĞRENCİ", "ACBDEEDCBAABCDECBADEBACDB"),
        Satir("2333010 7", "1", "B", "ÖRNEK İKİNCİ ÖĞRENCİ", "BDACE*DCBA ABCDECBAD EACD"),
        Satir("         ", "1", "A", "İSMİ UZUN OLAN ÖĞRENC", "ACBDAEDCBAABCDECB"),
    ];

    private static string Satir(string no, string tur, string kitapcik, string ad, string cevaplar) =>
        (no.PadRight(9) + new string(' ', 9) + tur + " " + kitapcik + ad.PadRight(21) + cevaplar).PadRight(SatirUzunlugu);
}
