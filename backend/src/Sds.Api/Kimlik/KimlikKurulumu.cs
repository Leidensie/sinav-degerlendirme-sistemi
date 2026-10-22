using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Sds.Application.Auth;
using Sds.Domain.Kullanicilar;

namespace Sds.Api.Kimlik;

public static class KimlikKurulumu
{
    public static IServiceCollection AddSdsKimlik(this IServiceCollection services, IConfiguration configuration)
    {
        var bolum = configuration.GetSection(JwtAyarlari.Bolum);
        var ayarlar = bolum.Get<JwtAyarlari>() ?? new JwtAyarlari();
        if (Encoding.UTF8.GetByteCount(ayarlar.Anahtar) < 32)
        {
            throw new InvalidOperationException(
                "'Jwt:Anahtar' en az 32 bayt olmalıdır. Kök dizindeki .env dosyasında Jwt__Anahtar değerini ayarlayın (openssl rand -base64 48).");
        }

        services.Configure<JwtAyarlari>(bolum);
        services.AddSingleton<ITokenUretici, JwtTokenUretici>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = ayarlar.Yayinci,
                    ValidAudience = ayarlar.Hedef,
                    IssuerSigningKey = JwtTokenUretici.Anahtar(ayarlar),
                    NameClaimType = SdsClaimTipleri.Ad,
                    RoleClaimType = SdsClaimTipleri.Rol,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };
            });

        var varsayilan = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(c => !c.User.HasClaim(SdsClaimTipleri.SifreDegistirmeli, "true"))
            .Build();

        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(varsayilan)
            .SetFallbackPolicy(varsayilan)
            .AddPolicy(Politikalar.SifreDegistirmeIzinli, p => p.RequireAuthenticatedUser())
            .AddPolicy(Politikalar.Yonetici, p => p.Combine(varsayilan).RequireRole(nameof(Rol.Admin)));

        return services;
    }

    public static Guid KullaniciId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(SdsClaimTipleri.KullaniciId), out var id)
            ? id
            : throw new InvalidOperationException("Token'da kullanıcı kimliği yok.");
}
