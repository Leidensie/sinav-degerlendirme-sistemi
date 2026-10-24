using System.Text;
using System.Text.RegularExpressions;

namespace Sds.Domain.OgrenmeCiktilari;

/// <summary>
/// Ders kodu düzeyinde öğrenme çıktısı (katalog). Kimliği metinden bağımsız ve kalıcıdır: metin düzeltilse de aynı çıktıdır. Vize,
/// final ve bütünlemede (ve sonraki yıllarda) aynı kimlikle kullanılan çıktı dönem düzeyinde birleştirilir (GEREKSINIMLER §7.6).
/// Her sınav, kullandığı metnin o anki halini kendi kaydına (<see cref="SinavCiktisi.Aciklama"/>) yazar; <see cref="Aciklama"/> en son
/// kaydedilen metindir ve "Getir" listesinde gösterilir.
/// </summary>
public class OgrenmeCiktisi
{
    public Guid Id { get; private set; }

    /// <summary>Normalleştirilmiş ders kodu.</summary>
    public string DersKodu { get; private set; } = string.Empty;

    public string Aciklama { get; private set; } = string.Empty;
    public Guid OlusturanId { get; private set; }
    public DateTimeOffset OlusturmaTarihi { get; private set; }
    public DateTimeOffset GuncellemeTarihi { get; private set; }

    private OgrenmeCiktisi()
    {
    }

    public OgrenmeCiktisi(string dersKodu, string aciklama, Guid olusturanId, DateTimeOffset zaman)
    {
        Id = Guid.NewGuid();
        DersKodu = dersKodu;
        Aciklama = CiktiMetni.Denetle(aciklama);
        OlusturanId = olusturanId;
        OlusturmaTarihi = zaman;
        GuncellemeTarihi = zaman;
    }

    /// <summary>Metin düzeltilir; kimlik değişmez.</summary>
    public void MetniGuncelle(string aciklama, DateTimeOffset zaman)
    {
        var temiz = CiktiMetni.Denetle(aciklama);
        if (temiz != Aciklama)
        {
            Aciklama = temiz;
            GuncellemeTarihi = zaman;
        }
    }
}

/// <summary>Çıktı metni kuralları.</summary>
public static partial class CiktiMetni
{
    public const int EnFazla = 1000;

    /// <summary>Baştaki/sondaki boşluklar atılır, iç boşluklar teke indirilir; boş ya da çok uzun metin reddedilir.</summary>
    public static string Denetle(string? metin)
    {
        var temiz = Bosluklar().Replace(metin ?? string.Empty, " ").Trim();
        if (temiz.Length == 0)
        {
            throw new IsKuraliHatasi("Öğrenme çıktısının açıklaması boş olamaz.");
        }

        if (temiz.Length > EnFazla)
        {
            throw new IsKuraliHatasi($"Öğrenme çıktısının açıklaması en fazla {EnFazla} karakter olabilir.");
        }

        return temiz;
    }

    /// <summary>
    /// "Aynı metin" karşılaştırması için anahtar: Türkçe harf, büyük/küçük harf, boşluk ve noktalama farkı yok sayılır.
    /// Hoca var olan bir çıktının metnini yeniden yazarsa mevcut çıktı önerilir (otomatik birleştirilmez).
    /// </summary>
    public static string KarsilastirmaAnahtari(string metin)
    {
        var ascii = TurkceMetin.AsciiBuyukHarf(metin);
        var sb = new StringBuilder(ascii.Length);
        foreach (var c in ascii.Where(char.IsLetterOrDigit))
        {
            sb.Append(c);
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Bosluklar();
}
