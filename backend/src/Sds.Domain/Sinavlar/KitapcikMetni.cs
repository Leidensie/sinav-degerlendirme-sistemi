namespace Sds.Domain.Sinavlar;

/// <summary>Soru kitapçığından okunan bir soru (GEREKSINIMLER-v2 §8a). Okunamayan kısım uydurulmaz, <see cref="Okunamadi"/> işaretlenir.</summary>
/// <param name="Secenekler">Şık harfi → şık metni (A–E).</param>
/// <param name="DogruCevap">Kitapçıkta işaretliyse doğru şık(lar) ("A", "CD"); değilse boş.</param>
/// <param name="Puan">Kitapçıkta yazılıysa sorunun puanı.</param>
public record SoruMetni(int SoruNo, string Metin, IReadOnlyDictionary<string, string> Secenekler, string? DogruCevap, decimal? Puan, bool Okunamadi);

/// <summary>Bir kitapçığın onaylanmış soru metinleri; sınava kaydedilir, eşleştirme ve çıktı önerisinde kullanılır.</summary>
public record KitapcikMetni(string Kitapcik, IReadOnlyList<SoruMetni> Sorular);

public static class KitapcikMetniKurali
{
    public const int EnFazlaSoru = 200;
    private const string Harfler = "ABCDE";

    /// <summary>Önizlemede düzeltilen soruları denetler, numara sırasıyla döner; doğru cevap büyük harfe çevrilir.</summary>
    public static IReadOnlyList<SoruMetni> Denetle(string kitapcik, IReadOnlyList<SoruMetni> sorular)
    {
        if (sorular.Count == 0 || sorular.Count > EnFazlaSoru)
        {
            throw new IsKuraliHatasi($"{kitapcik} kitapçığında 1 ile {EnFazlaSoru} arasında soru olmalıdır.");
        }

        var sirali = sorular.OrderBy(s => s.SoruNo).ToList();
        if (sirali.Select(s => s.SoruNo).Where((no, i) => no != i + 1).Any())
        {
            throw new IsKuraliHatasi($"{kitapcik} kitapçığında soru numaraları 1'den başlayıp ardışık olmalıdır.");
        }

        return sirali.Select(s =>
        {
            var metin = s.Metin?.Trim() ?? string.Empty;
            if (metin.Length == 0 && !s.Okunamadi)
            {
                throw new IsKuraliHatasi($"{kitapcik} kitapçığının {s.SoruNo}. sorusunun metni boş. Metni yazın ya da \"okunamadı\" olarak işaretleyin.");
            }

            var secenekler = (s.Secenekler ?? new Dictionary<string, string>())
                .Where(p => p.Key.Length == 1 && Harfler.Contains(char.ToUpperInvariant(p.Key[0])))
                .ToDictionary(p => p.Key.ToUpperInvariant(), p => p.Value.Trim());
            var dogru = string.IsNullOrWhiteSpace(s.DogruCevap) ? null : new string(s.DogruCevap.Trim().ToUpperInvariant().Distinct().Order().ToArray());
            if (dogru is not null && dogru.Any(h => !secenekler.ContainsKey(h.ToString())))
            {
                throw new IsKuraliHatasi($"{kitapcik} kitapçığının {s.SoruNo}. sorusunun doğru cevabı ({dogru}) şıklar arasında yok.");
            }

            if (s.Puan is < 0)
            {
                throw new IsKuraliHatasi($"{kitapcik} kitapçığının {s.SoruNo}. sorusunun puanı negatif olamaz.");
            }

            return s with { Metin = metin, Secenekler = secenekler, DogruCevap = dogru };
        }).ToList();
    }
}
