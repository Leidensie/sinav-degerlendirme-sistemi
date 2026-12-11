using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sds.Application.Auth;
using Sds.Application.Kullanicilar;
using Sds.Domain.Kullanicilar;

namespace Sds.Api.Kimlik;

public class JwtTokenUretici(IOptions<JwtAyarlari> ayarlar, TimeProvider saat) : ITokenUretici
{
    private readonly JsonWebTokenHandler _handler = new();

    public TokenBilgisi Uret(Kullanici kullanici)
    {
        var a = ayarlar.Value;
        var simdi = saat.GetUtcNow();
        var bitis = simdi.AddMinutes(a.SureDakika);

        var claims = new List<Claim>
        {
            new(SdsClaimTipleri.KullaniciId, kullanici.Id.ToString()),
            new(SdsClaimTipleri.Ad, kullanici.AdSoyad),
            new(SdsClaimTipleri.Eposta, kullanici.Eposta),
            new(SdsClaimTipleri.SifreDegistirmeli, kullanici.MustChangePassword ? "true" : "false"),
            new(SdsClaimTipleri.GuvenlikDamgasi, kullanici.GuvenlikDamgasi),
        };
        if (kullanici.BolumId is { } bolum)
        {
            claims.Add(new Claim(SdsClaimTipleri.Bolum, bolum.ToString()));
        }

        claims.AddRange(KullaniciBilgisi.RolAdlari(kullanici.Roller).Select(r => new Claim(SdsClaimTipleri.Rol, r)));

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = a.Yayinci,
            Audience = a.Hedef,
            IssuedAt = simdi.UtcDateTime,
            NotBefore = simdi.UtcDateTime,
            Expires = bitis.UtcDateTime,
            SigningCredentials = new SigningCredentials(Anahtar(a), SecurityAlgorithms.HmacSha256),
        });

        return new TokenBilgisi(token, bitis);
    }

    public static SymmetricSecurityKey Anahtar(JwtAyarlari a) => new(Encoding.UTF8.GetBytes(a.Anahtar));
}
