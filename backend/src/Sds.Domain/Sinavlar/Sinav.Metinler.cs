namespace Sds.Domain.Sinavlar;

/// <summary>
/// Soru kitapçığı metinleri ve sınavın genel değerlendirmesi (GEREKSINIMLER-v2 §8a, §8d). Metinler, öğretim elemanının önizlemede
/// onayladığı haliyle yazılır; kitapçıklar arası eşleştirme ve soru–çıktı önerisinde kullanılır. Değerlendirme metni analiz ekranında ve
/// TF-BM-SBA-01'in "Sınavın Değerlendirmesi" alanında görünür.
/// </summary>
public partial class Sinav
{
    public const int DegerlendirmeEnUzun = 4000;

    private List<KitapcikMetni> _kitapcikMetinleri = [];

    public IReadOnlyList<KitapcikMetni> KitapcikMetinleri
    {
        get => _kitapcikMetinleri;
        private set => _kitapcikMetinleri = value.ToList();
    }

    /// <summary>Öğretim elemanının yazdığı ya da yapay zeka taslağını düzenleyip kaydettiği genel değerlendirme.</summary>
    public string? Degerlendirme { get; private set; }

    public KitapcikMetni? KitapcikMetni(string kitapcik) => _kitapcikMetinleri.SingleOrDefault(k => k.Kitapcik == kitapcik);

    /// <summary>Onaylanan soru metinlerini kaydeder (aynı kitapçığınki değişir). Yalnız taslak çoktan seçmeli sınavda.</summary>
    public void KitapcikMetniniKaydet(string kitapcik, IReadOnlyList<SoruMetni> sorular, DateTimeOffset zaman)
    {
        CoktanSecmeliOlmali();
        TaslakOlmali();
        var harf = kitapcik?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!Kitapciklar.Harfler(Kitapciklar.EnFazla).Contains(harf))
        {
            throw new IsKuraliHatasi("Kitapçık A, B, C ya da D olmalıdır.");
        }

        var temiz = KitapcikMetniKurali.Denetle(harf, sorular);
        _kitapcikMetinleri = _kitapcikMetinleri.Where(k => k.Kitapcik != harf).Append(new KitapcikMetni(harf, temiz)).OrderBy(k => k.Kitapcik).ToList();
        Guncellendi(zaman);
    }

    /// <summary>Genel değerlendirmeyi kaydeder ya da (boş metinle) siler. Tamamlanmış sınavda yapılır; sihirbazı açmaz.</summary>
    public void DegerlendirmeyiKaydet(string? metin, DateTimeOffset zaman)
    {
        if (Durum != SinavDurumu.Tamamlandi)
        {
            throw new IsKuraliHatasi("Değerlendirme sınav tamamlandıktan sonra yazılır.");
        }

        var temiz = metin?.Trim();
        if (temiz?.Length > DegerlendirmeEnUzun)
        {
            throw new IsKuraliHatasi($"Değerlendirme en fazla {DegerlendirmeEnUzun} karakter olabilir.");
        }

        Degerlendirme = string.IsNullOrEmpty(temiz) ? null : temiz;
        Guncellendi(zaman);
    }
}
