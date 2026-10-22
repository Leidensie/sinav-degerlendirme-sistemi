using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.Auth;
using Sds.Application.Kullanicilar;

namespace Sds.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthServisi auth) : ControllerBase
{
    [HttpPost("giris")]
    [AllowAnonymous]
    public Task<GirisYaniti> Giris(GirisIstegi istek, CancellationToken ct) => auth.GirisYapAsync(istek, ct);

    [HttpGet("ben")]
    [Authorize(Policy = Politikalar.SifreDegistirmeIzinli)]
    public Task<KullaniciBilgisi> Ben(CancellationToken ct) => auth.BenAsync(User.KullaniciId(), ct);

    [HttpPost("sifre-degistir")]
    [Authorize(Policy = Politikalar.SifreDegistirmeIzinli)]
    public Task<GirisYaniti> SifreDegistir(SifreDegistirIstegi istek, CancellationToken ct) =>
        auth.SifreDegistirAsync(User.KullaniciId(), istek, ct);

    /// <summary>Her zaman 204 döner; e-postanın kayıtlı olup olmadığı belli edilmez.</summary>
    [HttpPost("sifremi-unuttum")]
    [AllowAnonymous]
    public async Task<NoContentResult> SifremiUnuttum(SifremiUnuttumIstegi istek, CancellationToken ct)
    {
        await auth.SifremiUnuttumAsync(istek, ct);
        return NoContent();
    }
}
