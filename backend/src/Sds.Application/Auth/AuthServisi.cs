using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

public class AuthServisi(
    IKullaniciDeposu kullanicilar,
    ISifreTalebiDeposu talepler,
    IBirimIs birimIs,
    ISifreHasher hasher,
    ITokenUretici tokenUretici,
    TimeProvider saat)
{
    public const string HataliGirisMesaji = "E-posta veya şifre hatalı.";

    public async Task<GirisYaniti> GirisYapAsync(GirisIstegi istek, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(istek.Eposta) || string.IsNullOrEmpty(istek.Sifre))
        {
            throw new KimlikDogrulamaHatasi(HataliGirisMesaji);
        }

        var kullanici = await kullanicilar.EpostaIleGetirAsync(istek.Eposta.Trim().ToLowerInvariant(), ct);
        if (kullanici is null || !hasher.Dogrula(kullanici.SifreHash, istek.Sifre))
        {
            throw new KimlikDogrulamaHatasi(HataliGirisMesaji);
        }

        if (!kullanici.Aktif)
        {
            throw new KimlikDogrulamaHatasi("Hesabınız pasif durumda. Lütfen sistem yöneticisiyle iletişime geçin.");
        }

        return Yanit(kullanici);
    }

    public async Task<KullaniciBilgisi> BenAsync(Guid kullaniciId, CancellationToken ct = default)
    {
        var kullanici = await AktifKullaniciAsync(kullaniciId, ct);
        return KullaniciBilgisi.Olustur(kullanici);
    }

    /// <summary>Şifreyi değiştirir ve zorunlu değiştirme bayrağı kalkmış yeni bir token döner.</summary>
    public async Task<GirisYaniti> SifreDegistirAsync(Guid kullaniciId, SifreDegistirIstegi istek, CancellationToken ct = default)
    {
        var kullanici = await AktifKullaniciAsync(kullaniciId, ct);

        if (!hasher.Dogrula(kullanici.SifreHash, istek.MevcutSifre ?? string.Empty))
        {
            throw new IsKuraliHatasi("Mevcut şifre hatalı.");
        }

        var hatalar = SifreKurali.Dogrula(istek.YeniSifre);
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar));
        }

        if (istek.YeniSifre == istek.MevcutSifre)
        {
            throw new IsKuraliHatasi("Yeni şifre mevcut şifreyle aynı olamaz.");
        }

        kullanici.SifreyiDegistir(hasher.Hashle(istek.YeniSifre));
        await birimIs.KaydetAsync(ct);
        return Yanit(kullanici);
    }

    /// <summary>
    /// Bekleyen bir sıfırlama talebi oluşturur. Hesabın var olup olmadığı dışarı sızdırılmaz:
    /// bilinmeyen, pasif ya da zaten bekleyen talebi olan hesaplar için sessizce hiçbir şey yapılmaz.
    /// </summary>
    public async Task SifremiUnuttumAsync(SifremiUnuttumIstegi istek, CancellationToken ct = default)
    {
        var eposta = EpostaKurali.Normallestir(istek.Eposta);
        var kullanici = await kullanicilar.EpostaIleGetirAsync(eposta, ct);
        if (kullanici is null || !kullanici.Aktif || await talepler.BekleyenVarMiAsync(kullanici.Id, ct))
        {
            return;
        }

        talepler.Ekle(new SifreSifirlamaTalebi(kullanici.Id, saat.GetUtcNow()));
        await birimIs.KaydetAsync(ct);
    }

    private async Task<Kullanici> AktifKullaniciAsync(Guid id, CancellationToken ct)
    {
        var kullanici = await kullanicilar.IdIleGetirAsync(id, ct);
        if (kullanici is null || !kullanici.Aktif)
        {
            throw new KimlikDogrulamaHatasi("Oturum geçersiz. Lütfen yeniden giriş yapın.");
        }

        return kullanici;
    }

    private GirisYaniti Yanit(Kullanici kullanici)
    {
        var token = tokenUretici.Uret(kullanici);
        return new GirisYaniti(token.Token, token.BitisZamani, KullaniciBilgisi.Olustur(kullanici));
    }
}
