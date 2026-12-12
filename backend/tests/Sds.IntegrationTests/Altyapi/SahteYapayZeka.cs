using Sds.Application.YapayZeka;
using Sds.Domain.Sinavlar;

namespace Sds.IntegrationTests.Altyapi;

/// <summary>
/// Testlerde gerçek API yerine (GEREKSINIMLER-v2 §8): varsayılan olarak yapılandırılmamış servis gibi davranır;
/// <see cref="Etkin"/> açılınca hazır yanıtlar döner ve gelen istekleri saklar (öğrenci bilgisi gitmediğini sınamak için).
/// </summary>
public sealed class SahteYapayZeka : IYapayZekaServisi
{
    public const string Model = "sahte-model";

    public bool Etkin { get; set; }

    /// <summary>Açıksa her çağrı servis hatası verir (kota, zaman aşımı gibi).</summary>
    public bool HataVer { get; set; }

    public KitapcikAyristirmasi Ayristirma { get; set; } = new([], []);

    public IReadOnlyList<SoruEslemeOnerisi> Eslemeler { get; set; } = [];

    public IReadOnlyList<SoruCiktiOnerisi> CiktiOnerileri { get; set; } = [];

    public string Degerlendirme { get; set; } = "Genel başarı orta düzeydedir.";

    public List<object> Istekler { get; } = [];

    public YapayZekaDurumu Durum => Etkin ? new(true, Model, "Sahte yapay zeka") : new BosYapayZekaServisi().Durum;

    public void Sifirla()
    {
        Etkin = false;
        HataVer = false;
        Ayristirma = new([], []);
        Eslemeler = [];
        CiktiOnerileri = [];
        Degerlendirme = "Genel başarı orta düzeydedir.";
        Istekler.Clear();
    }

    public Task<KitapcikAyristirmasi> KitapcikAyristirAsync(KitapcikBelgesi belge, CancellationToken ct = default) => Yanit(belge, Ayristirma);

    public Task<IReadOnlyList<SoruEslemeOnerisi>> KitapcikEslemeOnerAsync(
        IReadOnlyList<SoruMetni> aSorulari, string kitapcik, IReadOnlyList<SoruMetni> kitapcikSorulari, CancellationToken ct = default) =>
        Yanit((aSorulari, kitapcik, kitapcikSorulari), Eslemeler);

    public Task<IReadOnlyList<SoruCiktiOnerisi>> SoruCiktiOnerAsync(IReadOnlyList<SoruMetni> sorular, IReadOnlyList<CiktiMetni> ciktilar, CancellationToken ct = default) =>
        Yanit((sorular, ciktilar), CiktiOnerileri);

    public Task<string> DegerlendirmeUretAsync(DegerlendirmeVerisi veri, CancellationToken ct = default) => Yanit(veri, Degerlendirme);

    private Task<T> Yanit<T>(object istek, T yanit)
    {
        if (!Etkin)
        {
            throw new YapayZekaHatasi(BosYapayZekaServisi.YapilandirilmadiMesaji);
        }

        Istekler.Add(istek);
        return HataVer ? throw new YapayZekaHatasi("Yapay zeka kullanım kotası doldu.") : Task.FromResult(yanit);
    }
}
