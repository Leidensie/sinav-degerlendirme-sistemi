using System.Security.Claims;
using System.Text;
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
                o.Events = new JwtBearerEvents { OnTokenValidated = OturumuDogrulaAsync };
            });

        var varsayilan = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(c => !c.User.HasClaim(SdsClaimTipleri.SifreDegistirmeli, "true"))
            .Build();

        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(varsayilan)
            .SetFallbackPolicy(varsayilan)
            .AddPolicy(Politikalar.SifreDegistirmeIzinli, p => p.RequireAuthenticatedUser())
            .AddPolicy(Politikalar.Dekanlik, p => p.Combine(varsayilan).RequireRole(nameof(Rol.Dekanlik)))
            .AddPolicy(Politikalar.BolumBaskani, p => p.Combine(varsayilan).AddRequirements(new BolumErisimGereksinimi()))
            .AddPolicy(Politikalar.DersPanosu, p => p.Combine(varsayilan).RequireRole(nameof(Rol.OgretimElemani), nameof(Rol.Yardimci)))
            .AddPolicy(Politikalar.DersErisimi, p => p.Combine(varsayilan).AddRequirements(new DersErisimGereksinimi(SadeceSorumlu: false)))
            .AddPolicy(Politikalar.DersSorumlusu, p => p.Combine(varsayilan).AddRequirements(new DersErisimGereksinimi(SadeceSorumlu: true)));
        services.AddHttpContextAccessor();
        services.AddScoped<IAuthorizationHandler, DersErisimHandler>();
        services.AddScoped<IAuthorizationHandler, BolumErisimHandler>();

        return services;
    }

    /// <summary>
    /// İmzası geçerli token'ı veritabanıyla karşılaştırır: şifre değişmiş/sıfırlanmış ya da hesap pasifleşmişse
    /// güvenlik damgası tutmaz ve istek 401 alır.
    /// </summary>
    private static async Task OturumuDogrulaAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        var gecerli = Guid.TryParse(principal.FindFirstValue(SdsClaimTipleri.KullaniciId), out var id)
            && await context.HttpContext.RequestServices.GetRequiredService<AuthServisi>()
                .OturumGecerliMiAsync(id, principal.FindFirstValue(SdsClaimTipleri.GuvenlikDamgasi), context.HttpContext.RequestAborted);
        if (!gecerli)
        {
            context.Fail("Oturum artık geçerli değil.");
        }
    }

    public static Guid KullaniciId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(SdsClaimTipleri.KullaniciId), out var id)
            ? id
            : throw new InvalidOperationException("Token'da kullanıcı kimliği yok.");

    /// <summary>İsteği yapan kullanıcının kimliği, rolleri ve bölümü (token'dan).</summary>
    public static Sds.Application.IslemKayitlari.IsteyenKullanici Isteyen(this ClaimsPrincipal user) => new(
        user.KullaniciId(),
        user.FindAll(SdsClaimTipleri.Rol).Aggregate(Rol.Yok, (t, c) => Enum.TryParse<Rol>(c.Value, out var r) ? t | r : t),
        Guid.TryParse(user.FindFirstValue(SdsClaimTipleri.Bolum), out var b) ? b : null);
}
