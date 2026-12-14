using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Sds.Application.Auth;
using Microsoft.EntityFrameworkCore;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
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
        Fabrika.YapayZeka.Sifirla();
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

    /// <summary>
    /// Kullanıcıyı doğrudan veritabanına ekler. Dekanlık dışındaki roller <paramref name="bolumId"/> bölümüne (verilmezse başlangıç bölümü
    /// <see cref="VarsayilanKurum.BolumId"/>) bağlanır.
    /// </summary>
    protected async Task<Kullanici> KullaniciEkleAsync(
        string eposta, string sifre, Rol roller = Rol.OgretimElemani, bool sifreDegistirmeli = false, Guid? bolumId = null, string adSoyad = "Test Kullanıcısı")
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<ISifreHasher>();
        await KurumuHazirlaAsync(db);
        var kullanici = new Kullanici(
            adSoyad, eposta, "12345", null, roller, hasher.Hashle(sifre), sifreDegistirmeli,
            Kullanici.BolumGerekirMi(roller) ? bolumId ?? VarsayilanKurum.BolumId : null);
        db.Kullanicilar.Add(kullanici);
        await db.SaveChangesAsync();
        return kullanici;
    }

    /// <summary>Başlangıç fakültesi ve bölümü (testler tabloları boşalttığı için her test yeniden ekler).</summary>
    private static async Task KurumuHazirlaAsync(SdsDbContext db)
    {
        if (!await db.Fakulteler.AnyAsync(f => f.Id == VarsayilanKurum.FakulteId))
        {
            db.Fakulteler.Add(new Fakulte(VarsayilanKurum.FakulteAdi, VarsayilanKurum.FakulteId));
            db.Bolumler.Add(new Bolum(VarsayilanKurum.FakulteId, VarsayilanKurum.BolumAdi, VarsayilanKurum.BolumId));
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Başlangıç fakültesine yeni bir bölüm ekler.</summary>
    protected async Task<Guid> BolumEkleAsync(string ad)
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        await KurumuHazirlaAsync(db);
        var bolum = new Bolum(VarsayilanKurum.FakulteId, ad);
        db.Bolumler.Add(bolum);
        await db.SaveChangesAsync();
        return bolum.Id;
    }

    /// <summary>
    /// Dersi doğrudan veritabanına açar (bölüm başkanının işi; testlerin çoğu yalnız eğitmenin ekranlarını sınar): dönem yoksa açık olarak
    /// eklenir, <paramref name="egitmenId"/> dersin eğitmeni olur.
    /// </summary>
    protected async Task<Guid> DersAcAsync(
        Guid egitmenId, string kod = "BIL301", string ad = "Veri Yapıları", string yil = "2026-2027", Donem donem = Donem.Guz, Guid? bolumId = null)
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        await KurumuHazirlaAsync(db);
        var akademikDonem = await db.AkademikDonemler.FirstOrDefaultAsync(d => d.Yil == yil && d.Donem == donem);
        if (akademikDonem is null)
        {
            akademikDonem = new AkademikDonem(AkademikYil.Ayristir(yil), donem);
            db.AkademikDonemler.Add(akademikDonem);
        }

        var ders = new Ders(kod, ad, bolumId ?? VarsayilanKurum.BolumId, akademikDonem.Id, null, null, egitmenId, DateTimeOffset.UtcNow, egitmenId);
        db.Dersler.Add(ders);
        await db.SaveChangesAsync();
        return ders.Id;
    }

    /// <summary>Kullanıcının kimliği (token'dan değil veritabanından).</summary>
    protected async Task<Guid> KullaniciIdAsync(string eposta)
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        var normal = EpostaKurali.Normallestir(eposta);
        return (await db.Kullanicilar.SingleAsync(k => k.Eposta == normal)).Id;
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

    protected async Task<GirisYaniti> SifreDegistirAsync(string token, string mevcut, string yeni)
    {
        var yanit = await Istemci(token).PostAsJsonAsync("/api/auth/sifre-degistir", new { mevcutSifre = mevcut, yeniSifre = yeni });
        yanit.EnsureSuccessStatusCode();
        return (await yanit.Content.ReadFromJsonAsync<GirisYaniti>(JsonAyarlari.Api))!;
    }
}
