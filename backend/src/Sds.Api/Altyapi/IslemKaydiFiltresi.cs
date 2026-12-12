using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sds.Api.Kimlik;
using Sds.Application.Auth;
using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Application.IslemKayitlari;
using Sds.Application.YapayZeka;
using Sds.Domain.Dersler;
using Sds.Domain.IslemKayitlari;
using Sds.Domain.Kullanicilar;

namespace Sds.Api.Altyapi;

/// <summary>
/// Veri değiştiren uç başarıyla bitince işlem kaydı yazılır (GEREKSINIMLER-v2 §3). Her POST/PUT/DELETE ucu ya bu öznitelikle ya da
/// <see cref="IslemKaydiYokAttribute"/> ile işaretlenmelidir (testle denetlenir).
/// </summary>
/// <param name="ayrintiYaz">false ise istek içeriği (örn. şifre) kayda yazılmaz.</param>
[AttributeUsage(AttributeTargets.Method)]
public sealed class IslemAttribute(IslemTuru tur, string aciklama, bool ayrintiYaz = true) : Attribute
{
    public IslemTuru Tur { get; } = tur;
    public string Aciklama { get; } = aciklama;
    public bool AyrintiYaz { get; } = ayrintiYaz;
}

/// <summary>Bilerek kaydedilmeyen değiştirme ucu (gerekçe yazılır).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class IslemKaydiYokAttribute(string gerekce) : Attribute
{
    public string Gerekce { get; } = gerekce;
}

/// <summary>
/// <see cref="IslemAttribute"/> taşıyan uç hatasız bitince kaydı yazar: kullanıcı (girişte yanıttan), işlemin yapıldığı rol
/// (rotaya göre: yönetim → Dekanlık, bölüm → Bölüm Başkanı, ders → derste eğitmen ya da yardımcı), bölüm, ders, sınav türü,
/// açıklama (+ servisin <see cref="IslemBaglami"/>'na eklediği bilgi) ve istek içeriği. Kayıt yazılamazsa istek bozulmaz, hata loglanır.
/// </summary>
public class IslemKaydiFiltresi(
    IIslemKaydiDeposu depo,
    IDersDeposu dersler,
    IslemBaglami baglam,
    TimeProvider saat,
    ILogger<IslemKaydiFiltresi> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var islem = context.ActionDescriptor.EndpointMetadata.OfType<IslemAttribute>().FirstOrDefault();
        if (islem is null)
        {
            await next();
            return;
        }

        var ct = context.HttpContext.RequestAborted;
        var ayrinti = islem.AyrintiYaz ? Ayrinti(context.ActionArguments) : null;
        var dersId = Guid.TryParse(context.RouteData.Values["dersId"] as string, out var d) ? d : (Guid?)null;
        // Ders işlemden önce okunur: silinen dersin de etiketi kalsın.
        var ders = dersId is { } id ? await dersler.GetirAsync(id, ct) : null;

        var sonuc = await next();
        // Yapay zeka çağrısı başarısız olsa da kaydedilir (§8: her çağrı model adıyla); diğer işlemlerde yalnız başarılı olan.
        var yapayZekaHatasi = islem.Tur == IslemTuru.YapayZeka && sonuc.Exception is YapayZekaHatasi h ? h : null;
        if (yapayZekaHatasi is null
            && (sonuc.Exception is not null && !sonuc.ExceptionHandled
                || sonuc.Result is ObjectResult { StatusCode: >= 400 } or StatusCodeResult { StatusCode: >= 400 }))
        {
            return;
        }

        if (yapayZekaHatasi is not null)
        {
            baglam.Ekle($"Başarısız: {yapayZekaHatasi.Message}");
        }

        try
        {
            await YazAsync(context, sonuc, islem, ders, ayrinti, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "İşlem kaydı yazılamadı ({Tur})", islem.Tur);
        }
    }

    private async Task YazAsync(ActionExecutingContext context, ActionExecutedContext sonuc, IslemAttribute islem, Ders? ders, string? ayrinti, CancellationToken ct)
    {
        var user = context.HttpContext.User;
        Guid? kullaniciId = Guid.TryParse(user.FindFirstValue(SdsClaimTipleri.KullaniciId), out var k) ? k : null;
        var ad = user.FindFirstValue(SdsClaimTipleri.Ad) ?? string.Empty;
        var roller = RolleriOku(user);
        Guid? bolumId = Guid.TryParse(user.FindFirstValue(SdsClaimTipleri.Bolum), out var b) ? b : null;

        // Girişte token henüz isteğe bağlı değildir: kimlik yanıttan okunur.
        if (sonuc.Result is ObjectResult { Value: GirisYaniti giris })
        {
            kullaniciId = giris.Kullanici.Id;
            ad = giris.Kullanici.AdSoyad;
            roller = giris.Kullanici.Roller.Aggregate(Rol.Yok, (t, r) => Enum.TryParse<Rol>(r, out var x) ? t | x : t);
            bolumId = giris.Kullanici.BolumId;
        }

        var rotaBolum = Guid.TryParse(context.RouteData.Values["bolumId"] as string, out var rb) ? rb : (Guid?)null;
        string rol;
        if (rotaBolum is not null)
        {
            rol = RolAdi(Rol.BolumBaskani);
            bolumId = rotaBolum;
        }
        else if (context.HttpContext.Request.Path.StartsWithSegments("/api/yonetim"))
        {
            rol = RolAdi(Rol.Dekanlik);
            bolumId = null;
        }
        else if (ders is not null && kullaniciId is { } kid)
        {
            rol = ders.EgitmenMi(kid) ? RolAdi(Rol.OgretimElemani) : ders.YardimciMi(kid) ? RolAdi(Rol.Yardimci) : RolleriYaz(roller);
            bolumId = ders.BolumId;
        }
        else
        {
            rol = RolleriYaz(roller);
        }

        var aciklama = string.Join(" · ", new[] { islem.Aciklama }.Concat(baglam.Ekler));
        var sinav = SinavTuruBul(context) is { } tur ? DersSilmeKurali.SinavTuruAdi(tur) : null;
        var dersEtiketi = ders is null ? null : $"{ders.Kod} – {ders.Ad}";

        await depo.EkleAsync(
            new IslemKaydi(saat.GetUtcNow(), kullaniciId, ad, rol, islem.Tur, aciklama, bolumId, ders?.Id, dersEtiketi, sinav, ayrinti),
            ct);
    }

    /// <summary>Sınav türü rotada (<c>{tur}</c>) ya da gövdede (<c>Tur</c> alanı, örn. sınav oluşturma).</summary>
    private static SinavTuru? SinavTuruBul(ActionExecutingContext context)
    {
        if (context.RouteData.Values["tur"] is string t && Enum.TryParse<SinavTuru>(t, true, out var rota))
        {
            return rota;
        }

        foreach (var deger in context.ActionArguments.Values)
        {
            foreach (var ad in new[] { "Tur", "SinavTuru" })
            {
                if (deger?.GetType().GetProperty(ad)?.GetValue(deger) is SinavTuru govde)
                {
                    return govde;
                }
            }
        }

        return null;
    }

    private static Rol RolleriOku(ClaimsPrincipal user) =>
        user.FindAll(SdsClaimTipleri.Rol).Aggregate(Rol.Yok, (t, c) => Enum.TryParse<Rol>(c.Value, out var r) ? t | r : t);

    public static string RolAdi(Rol rol) => rol switch
    {
        Rol.Dekanlik => "Dekanlık",
        Rol.BolumBaskani => "Bölüm Başkanı",
        Rol.OgretimElemani => "Öğretim Elemanı",
        Rol.Yardimci => "Yardımcı Öğretim Elemanı",
        _ => rol.ToString(),
    };

    private static string RolleriYaz(Rol roller) =>
        string.Join(", ", new[] { Rol.Dekanlik, Rol.BolumBaskani, Rol.OgretimElemani, Rol.Yardimci }.Where(r => roller.HasFlag(r)).Select(RolAdi));

    /// <summary>İstek içeriği JSON olarak; rota kimlikleri (sütunlarda var) ve iptal belirteci atlanır, dosyanın yalnız adı yazılır.</summary>
    private static string? Ayrinti(IDictionary<string, object?> argumanlar)
    {
        var icerik = new Dictionary<string, object?>();
        foreach (var (ad, deger) in argumanlar)
        {
            switch (deger)
            {
                case CancellationToken or Guid or SinavTuru:
                    continue;
                case IFormFile dosya:
                    icerik[ad] = new { dosya.FileName, Boyut = dosya.Length };
                    break;
                default:
                    icerik[ad] = deger;
                    break;
            }
        }

        return icerik.Count == 0 ? null : JsonSerializer.Serialize(icerik, SistemAyarlari.Json);
    }
}
