namespace Sds.Domain.Kullanicilar;

/// <summary>
/// İlk ve sıfırlanan şifreler (GEREKSINIMLER-v2 §2): rastgele, en az <see cref="Uzunluk"/> karakter; en az bir küçük harf, bir büyük harf,
/// bir rakam ve bir sembol. Karışabilecek karakterler (0/O, 1/l/I) kullanılmaz. Kurala dayalı (e-posta + personel no) şifre yoktur.
/// </summary>
public static class GeciciSifreKurali
{
    public const int Uzunluk = 14;

    public const string KucukHarfler = "abcdefghijkmnpqrstuvwxyz";
    public const string BuyukHarfler = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    public const string Rakamlar = "23456789";
    public const string Semboller = "!@#$%*+-=?";

    /// <summary>
    /// Verilen rastgele sayı kaynağıyla (<c>ust</c> hariç [0, ust) aralığında tam sayı) şifre üretir. Her gruptan en az bir karakter
    /// konur, kalanlar tüm gruplardan seçilir, sonra karıştırılır.
    /// </summary>
    public static string Uret(Func<int, int> rastgele)
    {
        var tumu = KucukHarfler + BuyukHarfler + Rakamlar + Semboller;
        var karakterler = new List<char>
        {
            Sec(KucukHarfler, rastgele), Sec(BuyukHarfler, rastgele), Sec(Rakamlar, rastgele), Sec(Semboller, rastgele),
        };
        while (karakterler.Count < Uzunluk)
        {
            karakterler.Add(Sec(tumu, rastgele));
        }

        for (var i = karakterler.Count - 1; i > 0; i--)
        {
            var j = rastgele(i + 1);
            (karakterler[i], karakterler[j]) = (karakterler[j], karakterler[i]);
        }

        return new string(karakterler.ToArray());
    }

    public static bool GecerliMi(string sifre) =>
        sifre.Length >= 12
        && sifre.Any(char.IsLower)
        && sifre.Any(char.IsUpper)
        && sifre.Any(char.IsDigit)
        && sifre.Any(c => !char.IsLetterOrDigit(c));

    private static char Sec(string kume, Func<int, int> rastgele) => kume[rastgele(kume.Length)];
}
