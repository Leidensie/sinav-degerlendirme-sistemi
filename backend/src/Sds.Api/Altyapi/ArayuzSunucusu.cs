using Microsoft.Net.Http.Headers;

namespace Sds.Api.Altyapi;

/// <summary>
/// Tek imajlı kurulumda (kök <c>Dockerfile</c>, Render) derlenmiş arayüz API'nin <c>wwwroot</c> klasörüne kopyalanır ve buradan sunulur.
/// <c>wwwroot/index.html</c> yoksa (yerel <c>dotnet run</c>, testler) hiçbir şey eklenmez; arayüzü Vite sunar.
/// </summary>
public static class ArayuzSunucusu
{
    public static bool VarMi(IWebHostEnvironment ortam) =>
        !string.IsNullOrEmpty(ortam.WebRootPath) && File.Exists(Path.Combine(ortam.WebRootPath, "index.html"));

    /// <summary>Statik dosyalar: içerik özetli adlı derleme çıktısı (<c>/assets</c>) uzun süre, diğerleri her seferinde doğrulanarak önbelleklenir.</summary>
    public static void StatikDosyalariKullan(WebApplication app)
    {
        if (!VarMi(app.Environment))
        {
            return;
        }

        // Yanıt sıkıştırma yalnız arayüz dosyalarında: API yanıtları (token, öğrenci verisi) sıkıştırılmaz (BREACH).
        app.UseWhen(c => !c.Request.Path.StartsWithSegments("/api"), b => b.UseResponseCompression());
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = c => c.Context.Response.Headers[HeaderNames.CacheControl] =
                c.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
        });
    }

    /// <summary>İstemci tarafı yönlendirme: bilinmeyen yollar <c>index.html</c>'e, bilinmeyen <c>/api</c> yolları 404'e gider.</summary>
    public static void YonlendirmeleriEkle(WebApplication app)
    {
        if (!VarMi(app.Environment))
        {
            return;
        }

        app.MapFallback("/api/{**yol}", () => Results.NotFound()).AllowAnonymous();
        app.MapFallbackToFile("index.html", new StaticFileOptions
        {
            OnPrepareResponse = c => c.Context.Response.Headers[HeaderNames.CacheControl] = "no-cache",
        }).AllowAnonymous();
    }
}
