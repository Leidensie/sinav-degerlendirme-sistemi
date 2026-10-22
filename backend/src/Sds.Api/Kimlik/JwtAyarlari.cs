namespace Sds.Api.Kimlik;

public class JwtAyarlari
{
    public const string Bolum = "Jwt";

    public string Anahtar { get; set; } = string.Empty;
    public string Yayinci { get; set; } = "sds-api";
    public string Hedef { get; set; } = "sds-web";
    public int SureDakika { get; set; } = 480;
}
