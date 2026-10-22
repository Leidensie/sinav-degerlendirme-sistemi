using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Sds.Application.Auth;
using Sds.Domain.Kullanicilar;
using Sds.Infrastructure.Veritabani;

namespace Sds.IntegrationTests.Altyapi;

/// <summary>Her test boş bir veritabanıyla başlar ve ihtiyaç duyduğu veriyi kendisi kurar.</summary>
[Collection(ApiKoleksiyonu.Ad)]
public abstract class ApiTestiTemeli(ApiFabrikasi fabrika) : IAsyncLifetime
{
    protected ApiFabrikasi Fabrika { get; } = fabrika;

    public async Task InitializeAsync()
    {
        Fabrika.Saat.Sifirla();
        await Fabrika.VeritabaniniTemizleAsync();
    }

    public Task DisposeAsync() => Fabrika.VeritabaniniTemizleAsync();

    protected HttpClient Istemci(string? token = null)
    {
        var istemci = Fabrika.CreateClient();
        if (token is not null)
        {
            istemci.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return istemci;
    }

    protected async Task<Kullanici> KullaniciEkleAsync(
        string eposta, string sifre, Rol roller = Rol.OgretimUyesi, bool sifreDegistirmeli = false)
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<ISifreHasher>();
        var kullanici = new Kullanici("Test Kullanıcısı", eposta, "12345", null, roller, hasher.Hashle(sifre), sifreDegistirmeli);
        db.Kullanicilar.Add(kullanici);
        await db.SaveChangesAsync();
        return kullanici;
    }

    /// <summary>Veritabanındaki kullanıcı üzerinde doğrudan değişiklik yapar (henüz API'si olmayan işlemler için).</summary>
    protected async Task KullaniciyiDegistirAsync(Guid id, Action<Kullanici> degisiklik)
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        degisiklik(await db.Kullanicilar.FindAsync(id) ?? throw new InvalidOperationException("Kullanıcı yok"));
        await db.SaveChangesAsync();
    }

    protected Task<HttpResponseMessage> GirisIstegiAsync(string eposta, string sifre) =>
        Istemci().PostAsJsonAsync("/api/auth/giris", new { eposta, sifre });

    protected async Task<GirisYaniti> GirisAsync(string eposta, string sifre)
    {
        var yanit = await GirisIstegiAsync(eposta, sifre);
        yanit.EnsureSuccessStatusCode();
        return (await yanit.Content.ReadFromJsonAsync<GirisYaniti>(JsonAyarlari.Api))!;
    }
}
