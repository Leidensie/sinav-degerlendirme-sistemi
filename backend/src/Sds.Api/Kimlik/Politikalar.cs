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
}
