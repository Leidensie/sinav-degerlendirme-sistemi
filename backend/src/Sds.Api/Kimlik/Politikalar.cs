namespace Sds.Api.Kimlik;

public static class Politikalar
{
    /// <summary>
    /// Yalnızca giriş yapmış olmayı ister; şifresini değiştirmesi gereken kullanıcılar da geçer.
    /// Varsayılan politika ise bu kullanıcıları (şifre değiştirene kadar) reddeder.
    /// </summary>
    public const string SifreDegistirmeIzinli = nameof(SifreDegistirmeIzinli);

    /// <summary>Yönetim paneli: Admin rolü (yalnız Admin veya Admin + Öğretim Üyesi).</summary>
    public const string Yonetici = nameof(Yonetici);

    /// <summary>Ders panosu ve yeni ders: Öğretim Üyesi rolü.</summary>
    public const string OgretimUyesi = nameof(OgretimUyesi);

    /// <summary>
    /// Rotada <c>{dersId}</c> bulunan uçlar: Öğretim Üyesi rolü ve o dersin eğitmeni olmak (<see cref="DersErisimHandler"/>).
    /// </summary>
    public const string DersErisimi = nameof(DersErisimi);
}
