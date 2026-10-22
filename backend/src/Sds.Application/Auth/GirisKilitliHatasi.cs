namespace Sds.Application.Auth;

/// <summary>Çok fazla hatalı deneme nedeniyle giriş geçici olarak engellendi (HTTP 429).</summary>
public class GirisKilitliHatasi(string mesaj, TimeSpan kalanSure) : Exception(mesaj)
{
    public TimeSpan KalanSure { get; } = kalanSure;
}
