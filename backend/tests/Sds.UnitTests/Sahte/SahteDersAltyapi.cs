using Sds.Application.Dersler;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sahte;

/// <summary>Ders servisleri için bellek içi depolar. Kullanıcılar ve kayıt sayacı <see cref="SahteAltyapi"/>'dadır.</summary>
public class SahteDersAltyapi : IDersDeposu, IAkademikDonemDeposu, IDersSinavSorgusu
{
    public List<Ders> Dersler { get; } = [];
    public List<AkademikDonem> Donemler { get; } = [];

    /// <summary>Ders kimliğine göre girilmiş sınavlar.</summary>
    public Dictionary<Guid, List<DersSinavOzeti>> Sinavlar { get; } = [];

    public void SinavEkle(Guid dersId, SinavTuru tur, SinavDurumu durum = SinavDurumu.Tamamlandi)
    {
        if (!Sinavlar.TryGetValue(dersId, out var liste))
        {
            Sinavlar[dersId] = liste = [];
        }

        liste.Add(new DersSinavOzeti(tur, SinavFormati.CoktanSecmeli, durum, durum == SinavDurumu.Tamamlandi ? 5 : 1));
    }

    // IDersDeposu (AkademikDonem gezinti özelliği EF'in Include'unu taklit etmek için yansımayla doldurulur)
    public Task<Ders?> GetirAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Dersler.Where(d => d.Id == id).Select(Doldur).FirstOrDefault());

    public Task<IReadOnlyList<Ders>> KullanicininDersleriAsync(Guid kullaniciId, string yil, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Ders>>(
            Dersler.Select(Doldur).Where(d => d.ErisebilirMi(kullaniciId) && d.AkademikDonem!.Yil == yil).ToList());

    public Task<IReadOnlyList<string>> KullanicininYillariAsync(Guid kullaniciId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(
            Dersler.Where(d => d.ErisebilirMi(kullaniciId)).Select(d => Doldur(d).AkademikDonem!.Yil).Distinct().ToList());

    public Task<IReadOnlyList<Ders>> BolumunDersleriAsync(Guid bolumId, string yil, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Ders>>(Dersler.Select(Doldur).Where(d => d.BolumId == bolumId && d.AkademikDonem!.Yil == yil).ToList());

    public Task<IReadOnlyList<string>> BolumunYillariAsync(Guid bolumId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(Dersler.Where(d => d.BolumId == bolumId).Select(d => Doldur(d).AkademikDonem!.Yil).Distinct().ToList());

    public Task<bool> KodVarMiAsync(Guid akademikDonemId, string normalKod, CancellationToken ct = default) =>
        Task.FromResult(Dersler.Any(d => d.AkademikDonemId == akademikDonemId && d.Kod == normalKod));

    public Task<IReadOnlyDictionary<Guid, int>> EgitmenDersSayilariAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(Dersler.SelectMany(d => d.Egitmenler).GroupBy(e => e.KullaniciId).ToDictionary(g => g.Key, g => g.Count()));

    public Task<IReadOnlyDictionary<Guid, int>> YardimciDersSayilariAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(Dersler.SelectMany(d => d.Yardimcilar).GroupBy(e => e.KullaniciId).ToDictionary(g => g.Key, g => g.Count()));

    public Task<IReadOnlyDictionary<Guid, int>> BolumDersSayilariAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(Dersler.GroupBy(d => d.BolumId).ToDictionary(g => g.Key, g => g.Count()));

    public Task<IReadOnlyDictionary<Guid, int>> DonemDersSayilariAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(Dersler.GroupBy(d => d.AkademikDonemId).ToDictionary(g => g.Key, g => g.Count()));

    public Task<DersteRol?> ErisimAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default) =>
        Task.FromResult(Dersler.FirstOrDefault(d => d.Id == dersId) is { } d
            ? d.EgitmenMi(kullaniciId) ? DersteRol.Egitmen : d.YardimciMi(kullaniciId) ? DersteRol.Yardimci : (DersteRol?)null
            : null);

    public Task<bool> SaltOkunurMuAsync(Guid dersId, CancellationToken ct = default) =>
        Task.FromResult(Dersler.Any(d => d.Id == dersId && Doldur(d).AkademikDonem!.SaltOkunur));

    public void Ekle(Ders ders) => Dersler.Add(ders);

    public void Sil(Ders ders) => Dersler.Remove(ders);

    // IDersSinavSorgusu
    public Task<IReadOnlyList<DersSinavOzeti>> SinavlarAsync(Guid dersId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DersSinavOzeti>>(Sinavlar.GetValueOrDefault(dersId) ?? []);

    // IAkademikDonemDeposu
    public Task<AkademikDonem?> GetirAsync(string yil, Donem donem, CancellationToken ct = default) =>
        Task.FromResult(Donemler.FirstOrDefault(d => d.Yil == yil && d.Donem == donem));

    public Task<AkademikDonem?> IdIleGetirAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Donemler.FirstOrDefault(d => d.Id == id));

    public Task<IReadOnlyList<AkademikDonem>> TumuAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AkademikDonem>>(Donemler.ToList());

    public void Ekle(AkademikDonem donem) => Donemler.Add(donem);

    private Ders Doldur(Ders d)
    {
        typeof(Ders).GetProperty(nameof(Ders.AkademikDonem))!
            .SetValue(d, Donemler.Single(x => x.Id == d.AkademikDonemId));
        return d;
    }
}
