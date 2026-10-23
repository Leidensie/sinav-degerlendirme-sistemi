using Sds.Application.Ortak;
using Sds.Domain.Ogrenciler;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>
/// Listede aynı numara ikinci kez geçtiğinde: ad aynıysa tek kayıt sayılır (uyarı), ad farklıysa iki satır da
/// geçersizdir ve çakışan satır numaralarıyla hata verilir.
/// </summary>
internal static class TekrarDenetimi
{
    /// <returns>Çakışma varsa hata (numara <paramref name="cakisanlar"/>'a eklenir); aynı öğrenciyse <c>null</c>.</returns>
    public static DosyaMesaji? Denetle(string no, int ilkSatir, string ilkAd, int satir, string ad, HashSet<string> cakisanlar)
    {
        if (AdSoyadKurali.AyniMi(ilkAd, ad) && !cakisanlar.Contains(no))
        {
            return null;
        }

        cakisanlar.Add(no);
        return new DosyaMesaji(satir,
            $"{no} numarası {ilkSatir}. ve {satir}. satırlarda farklı adlarla geçiyor ('{ilkAd}' / '{ad}'). Bu numaralı kayıtlar alınmadı.");
    }

    public static DosyaMesaji AyniKayitUyarisi(string no, int ilkSatir, int satir) =>
        new(satir, $"{no} numarası {ilkSatir}. satırda da var (aynı öğrenci); tek kayıt sayıldı.");
}
