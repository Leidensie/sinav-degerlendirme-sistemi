namespace Sds.Domain.Notlandirma;

/// <summary>
/// Yöneticinin tanımladığı harf notu şemaları (GEREKSINIMLER §10, §11: birden fazla şema, sürümlü). Şema adı kimliktir (Türkçe büyük/küçük
/// harf farkı yok sayılır). Alt sınırları değişen şema yeni sürüm alır; sınavlara ve dönem kayıtlarına kopyalanmış eski sürümler değişmez.
/// </summary>
public static class HarfSemasiKatalogu
{
    public const int AdEnUzun = 40;

    /// <summary>Şemayı ekler ya da günceller; kaydedilen şemayla birlikte yeni listeyi döner.</summary>
    public static (IReadOnlyList<HarfNotuSemasi> Liste, HarfNotuSemasi Kaydedilen) Kaydet(
        IReadOnlyList<HarfNotuSemasi> mevcut, string ad, IReadOnlyList<HarfAraligi> araliklar)
    {
        var temizAd = ad?.Trim() ?? string.Empty;
        if (temizAd.Length > AdEnUzun)
        {
            throw new IsKuraliHatasi($"Şema adı en fazla {AdEnUzun} karakter olabilir.");
        }

        var temizAraliklar = (araliklar ?? []).Select(a => new HarfAraligi(TurkceMetin.BuyukHarf(a.Harf?.Trim() ?? string.Empty), a.AltSinir)).ToList();
        var eski = mevcut.FirstOrDefault(s => AyniAd(s.Ad, temizAd));
        var sema = eski is null
            ? new HarfNotuSemasi(temizAd, 1, temizAraliklar)
            : eski.Araliklar.SequenceEqual(temizAraliklar) ? eski : new HarfNotuSemasi(eski.Ad, eski.Surum + 1, temizAraliklar);

        var hatalar = sema.Dogrula();
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar));
        }

        var liste = mevcut.Select(s => ReferenceEquals(s, eski) ? sema : s).ToList();
        if (eski is null)
        {
            liste.Add(sema);
        }

        return (liste, sema);
    }

    /// <summary>Kullanımdaki (yönetmeliğin etkin) şeması silinemez.</summary>
    public static IReadOnlyList<HarfNotuSemasi> Sil(IReadOnlyList<HarfNotuSemasi> mevcut, string ad, string etkinSema)
    {
        var sema = mevcut.FirstOrDefault(s => AyniAd(s.Ad, ad)) ?? throw new IsKuraliHatasi("Şema bulunamadı.");
        if (AyniAd(sema.Ad, etkinSema))
        {
            throw new IsKuraliHatasi("Yönetmelikte kullanılan şema silinemez; önce başka bir şema seçin.");
        }

        return mevcut.Where(s => !ReferenceEquals(s, sema)).ToList();
    }

    private static bool AyniAd(string a, string b) => TurkceMetin.AsciiBuyukHarf(a.Trim()) == TurkceMetin.AsciiBuyukHarf(b.Trim());
}
