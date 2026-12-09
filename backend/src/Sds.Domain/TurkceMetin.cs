using System.Text;

namespace Sds.Domain;

public static class TurkceMetin
{
    /// <summary>Türkçe harfleri ASCII karşılığına indirip büyük harfe çevirir (ı/i/İ → I, ş → S, ğ → G, ü → U, ö → O, ç → C).</summary>
    public static string AsciiBuyukHarf(string metin)
    {
        var sb = new StringBuilder(metin.Length);
        foreach (var c in metin)
        {
            sb.Append(c switch
            {
                'ı' or 'i' or 'İ' or 'I' => 'I',
                'ş' or 'Ş' => 'S',
                'ğ' or 'Ğ' => 'G',
                'ü' or 'Ü' => 'U',
                'ö' or 'Ö' => 'O',
                'ç' or 'Ç' => 'C',
                _ => char.ToUpperInvariant(c),
            });
        }

        return sb.ToString();
    }

    /// <summary>Türkçe kurallarıyla büyük harf (i → İ, ı → I).</summary>
    public static string BuyukHarf(string metin) => metin.ToUpper(new System.Globalization.CultureInfo("tr-TR"));

    /// <summary>Sayının okunuşuna göre yönelme eki: 1 → "'e", 2 → "'ye", 6 → "'ya", 10 → "'a" (örn. "ÖÇ2'ye").</summary>
    public static string YonelmeEki(int sayi)
    {
        var n = Math.Abs(sayi);
        var birler = n % 10;
        var onlar = n / 10 % 10;
        var ek = birler switch
        {
            1 or 3 or 4 or 5 or 8 => "e",
            2 or 7 => "ye",
            6 => "ya",
            9 => "a",
            _ when n == 0 => "a",
            _ when onlar != 0 => onlar switch
            {
                2 or 5 => "ye",
                7 or 8 => "e",
                _ => "a",
            },
            // 100, 1000 ...: "yüz"e, "bin"e
            _ => "e",
        };
        return "'" + ek;
    }
}
