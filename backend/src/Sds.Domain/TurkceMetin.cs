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
}
