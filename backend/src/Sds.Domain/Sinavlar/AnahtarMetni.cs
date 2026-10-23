using System.Text;

namespace Sds.Domain.Sinavlar;

/// <summary>
/// Cevap anahtarının tek satırlık metin biçimi (GEREKSINIMLER §7.2): <c>ABCDE...</c>; çoklu doğru için köşeli parantez
/// (<c>AB[CD]E</c> → 3. soru C veya D), girilmemiş soru için <c>-</c>. Boşluklar yok sayılır, küçük harf büyür.
/// Her soru, doğru şıkların sıralı birleşimiyle tutulur: <c>"A"</c>, <c>"CD"</c>; girilmemişse boş metin.
/// Arayüzdeki (frontend) <c>anahtarMetni.ts</c> bu kuralın aynısıdır.
/// </summary>
public static class AnahtarMetni
{
    public const char Bos = '-';

    public record Sonuc(IReadOnlyList<string> Cevaplar, IReadOnlyList<string> Hatalar)
    {
        public bool Gecerli => Hatalar.Count == 0;
    }

    public static Sonuc Ayristir(string? metin, bool cokluDogru)
    {
        var cevaplar = new List<string>();
        var hatalar = new List<string>();
        var girdi = metin ?? string.Empty;

        for (var i = 0; i < girdi.Length; i++)
        {
            var c = girdi[i];
            if (char.IsWhiteSpace(c))
            {
                continue;
            }

            if (c == Bos)
            {
                cevaplar.Add(string.Empty);
                continue;
            }

            if (c == '[')
            {
                var kapanis = girdi.IndexOf(']', i + 1);
                if (kapanis < 0)
                {
                    hatalar.Add($"{i + 1}. karakterde açılan köşeli parantez kapatılmamış.");
                    break;
                }

                var grup = girdi[(i + 1)..kapanis].Where(ch => !char.IsWhiteSpace(ch)).ToList();
                var soruNo = cevaplar.Count + 1;
                var gecersiz = grup.Where(ch => !CevapAnahtariKurali.GecerliSik(ch)).ToList();
                if (grup.Count == 0)
                {
                    hatalar.Add($"{soruNo}. soru: köşeli parantezin içi boş.");
                }
                else if (gecersiz.Count > 0)
                {
                    hatalar.Add($"{soruNo}. soru: köşeli parantez içinde geçersiz karakter ('{gecersiz[0]}'); yalnızca A–E kullanılabilir.");
                }

                var siklar = CevapAnahtariKurali.Normallestir(new string(grup.Where(CevapAnahtariKurali.GecerliSik).ToArray()));
                if (!cokluDogru && siklar.Length > 1)
                {
                    hatalar.Add($"{soruNo}. soru: birden fazla doğru şık için \"Birden fazla şıkkı doğru kabul et\" seçeneğini açın.");
                }

                cevaplar.Add(siklar);
                i = kapanis;
                continue;
            }

            if (c == ']')
            {
                hatalar.Add($"{i + 1}. karakterde açılmamış bir köşeli parantez kapatılıyor.");
                continue;
            }

            if (!CevapAnahtariKurali.GecerliSik(c))
            {
                hatalar.Add($"{i + 1}. karakter ('{c}') geçersiz; yalnızca A–E, '-' ve köşeli parantez kullanılabilir.");
                continue;
            }

            cevaplar.Add(char.ToUpperInvariant(c).ToString());
        }

        return new Sonuc(cevaplar, hatalar);
    }

    public static string Yaz(IEnumerable<string> cevaplar)
    {
        var sb = new StringBuilder();
        foreach (var cevap in cevaplar)
        {
            sb.Append(cevap.Length switch
            {
                0 => Bos.ToString(),
                1 => cevap,
                _ => $"[{cevap}]",
            });
        }

        return sb.ToString();
    }

    /// <summary>Yapıştırılan metnin soru sayısı tutmuyorsa gösterilen uyarı; tutuyorsa <c>null</c>.</summary>
    public static string? UzunlukUyarisi(int bulunan, int soruSayisi) =>
        bulunan == soruSayisi ? null : $"Metinde {bulunan} soru var, soru sayısı {soruSayisi}.";

    /// <summary>Optik satırının cevapları (<c>A–E</c> ya da <c>-</c>) anahtar cevaplarına çevrilir.</summary>
    public static IReadOnlyList<string> OptiktenAl(string optikCevaplari) =>
        optikCevaplari.Select(c => CevapAnahtariKurali.GecerliSik(c) ? char.ToUpperInvariant(c).ToString() : string.Empty).ToList();
}
