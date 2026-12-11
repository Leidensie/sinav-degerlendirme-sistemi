using Sds.Application.Kullanicilar;
using Sds.Application.Kurum;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

public class AuthServisi(
    IKullaniciDeposu kullanicilar,
    ISifreTalebiDeposu talepler,
    IGirisDenemesiDeposu denemeler,
    GirisKilidiKurali kilitKurali,
    IBirimIs birimIs,
    ISifreHasher hasher,
    ITokenUretici tokenUretici,
    IKurumDeposu kurum,
    TimeProvider saat)
{
    public const string HataliGirisMesaji = "E-posta veya şifre hatalı.";

    /// <summary>
    /// Aynı e-posta için art arda <see cref="GirisKilidiKurali.MaksHataliDeneme"/> hatalı denemeden sonra giriş
    /// <see cref="GirisKilidiKurali.KilitSuresi"/> boyunca engellenir; kilitliyken şifre hiç denenmez.
    /// </summary>
    public async Task<GirisYaniti> GirisYapAsync(GirisIstegi istek, CancellationToken ct = default)
    {
        var eposta = (istek.Eposta ?? string.Empty).Trim().ToLowerInvariant();
        if (eposta.Length == 0 || eposta.Length > 256 || string.IsNullOrEmpty(istek.Sifre))
        {
            throw new KimlikDogrulamaHatasi(HataliGirisMesaji);
        }

        var simdi = saat.GetUtcNow();
        var deneme = await denemeler.GetirAsync(eposta, ct);
        if (deneme is not null && deneme.KilitliMi(simdi))
        {
            throw KilitHatasi(deneme.KalanKilitSuresi(simdi));
        }

        var kullanici = await kullanicilar.EpostaIleGetirAsync(eposta, ct);
        if (kullanici is null || !hasher.Dogrula(kullanici.SifreHash, istek.Sifre))
        {
            if (deneme is null)
            {
                deneme = new GirisDenemesi(eposta);
                denemeler.Ekle(deneme);
            }

            deneme.HataliDenemeKaydet(simdi, kilitKurali);
            await birimIs.KaydetAsync(ct);

            if (deneme.KilitliMi(simdi))
            {
                throw KilitHatasi(deneme.KalanKilitSuresi(simdi));
            }

            throw new KimlikDogrulamaHatasi($"{HataliGirisMesaji} Kalan deneme hakkınız: {deneme.KalanHak(kilitKurali)}.");
        }

        if (deneme is not null)
        {
            denemeler.Sil(deneme);
            await birimIs.KaydetAsync(ct);
        }

        if (!kullanici.Aktif)
        {
            throw new KimlikDogrulamaHatasi("Hesabınız pasif durumda. Lütfen bölüm başkanınızla ya da Dekanlıkla iletişime geçin.");
        }

        return await YanitAsync(kullanici, ct);
    }

    /// <summary>
    /// Her istekte token doğrulandıktan sonra çağrılır: kullanıcı hâlâ aktif mi ve token'daki güvenlik damgası
    /// güncel mi? Şifre değişmiş/sıfırlanmış ya da hesap pasifleşmişse false döner.
    /// </summary>
    public async Task<bool> OturumGecerliMiAsync(Guid kullaniciId, string? guvenlikDamgasi, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(guvenlikDamgasi))
        {
            return false;
        }

        var kullanici = await kullanicilar.IdIleGetirAsync(kullaniciId, ct);
        return kullanici is not null && kullanici.Aktif && kullanici.GuvenlikDamgasi == guvenlikDamgasi;
    }

    public async Task<KullaniciBilgisi> BenAsync(Guid kullaniciId, CancellationToken ct = default)
    {
        var kullanici = await AktifKullaniciAsync(kullaniciId, ct);
        return await BilgiAsync(kullanici, ct);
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
        return await YanitAsync(kullanici, ct);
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

    private GirisKilitliHatasi KilitHatasi(TimeSpan kalan)
    {
        var saniye = Math.Max(1, (int)Math.Ceiling(kalan.TotalSeconds));
        var kalanMetni = saniye >= 60 ? $"{(int)Math.Ceiling(saniye / 60.0)} dakika" : $"{saniye} saniye";
        return new GirisKilitliHatasi(
            $"Çok fazla hatalı giriş denemesi yapıldı. Güvenliğiniz için bu e-posta adresiyle giriş "
            + $"{kilitKurali.KilitSuresi.TotalMinutes:0} dakika süreyle engellendi. Lütfen {kalanMetni} sonra tekrar deneyin.",
            kalan);
    }

    private async Task<GirisYaniti> YanitAsync(Kullanici kullanici, CancellationToken ct)
    {
        var token = tokenUretici.Uret(kullanici);
        return new GirisYaniti(token.Token, token.BitisZamani, await BilgiAsync(kullanici, ct));
    }

    private async Task<KullaniciBilgisi> BilgiAsync(Kullanici kullanici, CancellationToken ct) =>
        KullaniciBilgisi.Olustur(kullanici, kullanici.BolumId is { } b ? (await kurum.BolumAsync(b, ct))?.Ad : null);
}
