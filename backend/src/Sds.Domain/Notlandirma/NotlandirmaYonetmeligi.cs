namespace Sds.Domain.Notlandirma;

/// <param name="AltSinir">Bu harfin en düşük puanı (100 üzerinden, dahil).</param>
public record HarfAraligi(string Harf, decimal AltSinir);

/// <summary>
/// Harf notu şeması (GEREKSINIMLER §10): harfler yüksekten düşüğe, her biri alt sınırıyla. Şema sınava ve dönem kaydına
/// snapshot olarak kopyalanır; yönetici sonradan değiştirse de eski raporlar değişmez. Düzenleme sayfası Aşama 10'da.
/// </summary>
public record HarfNotuSemasi(string Ad, int Surum, IReadOnlyList<HarfAraligi> Araliklar)
{
    /// <summary>Mevcut sistemdeki 7 harf; alt sınırlar değiştirilebilir varsayılanlardır.</summary>
    public static readonly HarfNotuSemasi Varsayilan = new(
        "Varsayılan",
        1,
        [new("AA", 90), new("BA", 85), new("BB", 80), new("CB", 70), new("CC", 60), new("DC", 50), new("FF", 0)]);

    public IReadOnlyList<string> Harfler() => Araliklar.Select(a => a.Harf).ToList();

    public bool AyniMi(HarfNotuSemasi diger) =>
        Ad == diger.Ad && Surum == diger.Surum && Araliklar.SequenceEqual(diger.Araliklar);

    public IReadOnlyList<string> Dogrula()
    {
        var hatalar = new List<string>();
        if (string.IsNullOrWhiteSpace(Ad))
        {
            hatalar.Add("Şema adı boş olamaz.");
        }

        if (Araliklar is null || Araliklar.Count < 2)
        {
            hatalar.Add("Harf notu şemasında en az iki harf olmalıdır.");
            return hatalar;
        }

        if (Araliklar.Any(a => string.IsNullOrWhiteSpace(a.Harf) || a.Harf.Trim().Length > 4))
        {
            hatalar.Add("Harf adı boş olamaz ve en fazla 4 karakter olmalıdır.");
        }

        foreach (var tekrar in Araliklar.GroupBy(a => a.Harf.Trim().ToUpperInvariant()).Where(g => g.Count() > 1))
        {
            hatalar.Add($"{tekrar.Key} harfi şemada iki kez geçiyor.");
        }

        if (Araliklar.Any(a => a.AltSinir is < 0 or > 100))
        {
            hatalar.Add("Alt sınırlar 0 ile 100 arasında olmalıdır.");
        }

        for (var i = 1; i < Araliklar.Count; i++)
        {
            if (Araliklar[i].AltSinir >= Araliklar[i - 1].AltSinir)
            {
                hatalar.Add("Harfler alt sınıra göre azalan sırada olmalıdır (en yüksek harf başta).");
                break;
            }
        }

        if (Araliklar[^1].AltSinir != 0)
        {
            hatalar.Add("En düşük harfin alt sınırı 0 olmalıdır (her puan bir harf almalıdır).");
        }

        return hatalar;
    }
}

/// <summary>
/// Notlandırma yönetmeliği (GEREKSINIMLER §10, §11): harf şeması, sınav ağırlıkları, geçme eşiği, şartlı harf(ler) ve GANO eşiği.
/// <c>SistemAyari</c>'nda tutulur; dönem değerlendirmesi açılırken dönem kaydına, sınav tamamlanırken (yalnız şema) sınava kopyalanır.
/// Bütünlemenin ağırlığı finalinkidir (finalin yerine geçer).
/// </summary>
/// <param name="VizeAgirligi">% (varsayılan 40).</param>
/// <param name="FinalAgirligi">% (varsayılan 60); bütünleme de bu ağırlığı taşır.</param>
/// <param name="GecmeEsigi">Ağırlıklı ortalama bu değer ve üzerindeyse (şartlı harf değilse) Geçti.</param>
/// <param name="SartliHarfler">Bu harfi alan öğrenci GANO'ya göre geçer/kalır; GANO yoksa "Şartlı".</param>
/// <param name="GanoEsigi">Şartlı harfte geçmek için gereken en düşük GANO (dahil).</param>
public record NotlandirmaYonetmeligi(
    HarfNotuSemasi HarfSemasi,
    decimal VizeAgirligi,
    decimal FinalAgirligi,
    decimal GecmeEsigi,
    IReadOnlyList<string> SartliHarfler,
    decimal GanoEsigi)
{
    public const decimal GanoEnFazla = 4;

    public static readonly NotlandirmaYonetmeligi Varsayilan = new(HarfNotuSemasi.Varsayilan, 40, 60, 60, ["DC"], 2.50m);

    public IReadOnlyList<string> Dogrula()
    {
        var hatalar = new List<string>();
        if (HarfSemasi is null)
        {
            hatalar.Add("Harf notu şeması tanımlı değil.");
        }
        else
        {
            hatalar.AddRange(HarfSemasi.Dogrula());
        }

        if (VizeAgirligi is < 0 or > 100 || FinalAgirligi is < 0 or > 100 || VizeAgirligi + FinalAgirligi != 100)
        {
            hatalar.Add("Vize ve final ağırlıklarının toplamı %100 olmalıdır.");
        }

        if (GecmeEsigi is < 0 or > 100)
        {
            hatalar.Add("Geçme eşiği 0 ile 100 arasında olmalıdır.");
        }

        if (GanoEsigi is < 0 or > GanoEnFazla)
        {
            hatalar.Add("GANO eşiği 0 ile 4 arasında olmalıdır.");
        }

        var harfler = HarfSemasi?.Harfler() ?? [];
        foreach (var h in (SartliHarfler ?? []).Where(h => !harfler.Contains(h)))
        {
            hatalar.Add($"Şartlı harf {h} harf şemasında yok.");
        }

        return hatalar;
    }

    /// <summary>İçerik eşitliği (listeler dahil); kayıt eşitliği listeleri referansla karşılaştırır.</summary>
    public bool AyniMi(NotlandirmaYonetmeligi diger) =>
        HarfSemasi.AyniMi(diger.HarfSemasi)
        && VizeAgirligi == diger.VizeAgirligi
        && FinalAgirligi == diger.FinalAgirligi
        && GecmeEsigi == diger.GecmeEsigi
        && SartliHarfler.SequenceEqual(diger.SartliHarfler)
        && GanoEsigi == diger.GanoEsigi;
}
