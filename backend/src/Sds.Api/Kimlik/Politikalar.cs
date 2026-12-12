namespace Sds.Api.Kimlik;

/// <summary>Yetki politikaları (GEREKSINIMLER-v2 §1). Menüyü gizlemek yetmez: her uç bu politikalardan biriyle sunucuda denetlenir.</summary>
public static class Politikalar
{
    /// <summary>
    /// Yalnızca giriş yapmış olmayı ister; şifresini değiştirmesi gereken kullanıcılar da geçer.
    /// Varsayılan politika ise bu kullanıcıları (şifre değiştirene kadar) reddeder.
    /// </summary>
    public const string SifreDegistirmeIzinli = nameof(SifreDegistirmeIzinli);

    /// <summary>Fakülte düzeyi: dönemler, bölümler, başkan ataması, notlandırma ve optik form ayarları.</summary>
    public const string Dekanlik = nameof(Dekanlik);

    /// <summary>Rotada <c>{bolumId}</c> bulunan uçlar: o bölümün başkanı olmak (<see cref="BolumErisimHandler"/>).</summary>
    public const string BolumBaskani = nameof(BolumBaskani);

    /// <summary>Ders panosu: öğretim elemanı ya da yardımcı rolü.</summary>
    public const string DersPanosu = nameof(DersPanosu);

    /// <summary>Rotada <c>{dersId}</c> bulunan uçlar: dersin eğitmeni ya da yardımcısı (<see cref="DersErisimHandler"/>).</summary>
    public const string DersErisimi = nameof(DersErisimi);

    /// <summary>Yalnız dersin eğitmeni: yardımcı atama/kaldırma, raporu bölüm başkanlığına gönderme.</summary>
    public const string DersSorumlusu = nameof(DersSorumlusu);
}
