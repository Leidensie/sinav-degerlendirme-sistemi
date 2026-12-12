namespace Sds.Api.Kimlik;

/// <summary>Token içindeki claim adları (gelen claim'ler eşlenmez, adlar olduğu gibi kalır).</summary>
public static class SdsClaimTipleri
{
    public const string KullaniciId = "sub";
    public const string Ad = "name";
    public const string Eposta = "email";
    public const string Rol = "role";

    /// <summary>Kullanıcının bağlı olduğu bölüm (Dekanlıkta yok).</summary>
    public const string Bolum = "bolum";

    /// <summary>"true" ise kullanıcı yalnızca şifre değiştirme uçlarına erişebilir.</summary>
    public const string SifreDegistirmeli = "sifre_degistirmeli";

    /// <summary>Kullanıcının güvenlik damgası; her istekte veritabanındakiyle karşılaştırılır.</summary>
    public const string GuvenlikDamgasi = "damga";
}
