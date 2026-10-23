using System.Globalization;
using System.Text;

namespace Sds.Application.Ortak;

/// <summary>
/// Excel başlıklarını karşılaştırmak için sadeleştirir: Türkçe harfler Latin karşılığına iner, büyük harfe çevrilir,
/// harf ve rakam dışındaki her şey atılır. Örn. "Öğr. No" → "OGRNO", "Adı Soyadı" → "ADISOYADI".
/// </summary>
public static class BaslikMetni
{
    public static string Normallestir(string? baslik)
    {
        if (string.IsNullOrWhiteSpace(baslik))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(baslik.Length);
        foreach (var c in baslik.Replace('ı', 'i').Replace('İ', 'I').Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToUpperInvariant(c));
            }
        }

        return sb.ToString();
    }
}
