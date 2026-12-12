using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.Auth;
using Sds.Application.Kullanicilar;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthServisi auth) : ControllerBase
{
    [Islem(IslemTuru.Giris, "Sisteme giriş yapıldı", ayrintiYaz: false)]
    [HttpPost("giris")]
    [AllowAnonymous]
    public Task<GirisYaniti> Giris(GirisIstegi istek, CancellationToken ct) => auth.GirisYapAsync(istek, ct);

    [HttpGet("ben")]
    [Authorize(Policy = Politikalar.SifreDegistirmeIzinli)]
    public Task<KullaniciBilgisi> Ben(CancellationToken ct) => auth.BenAsync(User.KullaniciId(), ct);

    [Islem(IslemTuru.SifreDegistirme, "Şifre değiştirildi", ayrintiYaz: false)]
    [HttpPost("sifre-degistir")]
    [Authorize(Policy = Politikalar.SifreDegistirmeIzinli)]
    public Task<GirisYaniti> SifreDegistir(SifreDegistirIstegi istek, CancellationToken ct) =>
        auth.SifreDegistirAsync(User.KullaniciId(), istek, ct);

    /// <summary>Token istemcide silinir; bu uç yalnız çıkışı işlem kaydına yazar.</summary>
    [Islem(IslemTuru.Cikis, "Sistemden çıkış yapıldı")]
    [HttpPost("cikis")]
    [Authorize(Policy = Politikalar.SifreDegistirmeIzinli)]
    public NoContentResult Cikis() => NoContent();

    /// <summary>Her zaman 204 döner; e-postanın kayıtlı olup olmadığı belli edilmez.</summary>
    [IslemKaydiYok("Anonim talep; e-postanın kayıtlı olup olmadığı belli edilmez. Talebin onayı ya da reddi kaydedilir.")]
    [HttpPost("sifremi-unuttum")]
    [AllowAnonymous]
    public async Task<NoContentResult> SifremiUnuttum(SifremiUnuttumIstegi istek, CancellationToken ct)
    {
        await auth.SifremiUnuttumAsync(istek, ct);
        return NoContent();
    }
}
