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

    /// <summary>Bologna'daki (ders veri kaynağındaki) sırası; elle girilen çıktıda boş.</summary>
    public int? Sira { get; private set; }

    /// <summary>Metin her değiştiğinde artar. Eski sınavlar kullandıkları metnin kopyasını tuttuğu için etkilenmez.</summary>
    public int Surum { get; private set; } = 1;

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
            Surum++;
            GuncellemeTarihi = zaman;
        }
    }

    /// <summary>Kaynaktaki sırası (1'den başlar).</summary>
    public void SiraAta(int sira, DateTimeOffset zaman)
    {
        if (sira < 1)
        {
            throw new IsKuraliHatasi("Öğrenme çıktısının sırası 1 ya da daha büyük olmalıdır.");
        }

        if (Sira != sira)
        {
            Sira = sira;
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

    [GeneratedRegex(@"\s+")]
    private static partial Regex Bosluklar();
}
