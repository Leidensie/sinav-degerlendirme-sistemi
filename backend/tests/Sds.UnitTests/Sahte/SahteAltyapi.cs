using Sds.Application.Auth;
using Sds.Application.Kullanicilar;
using Sds.Application.Kurum;
using Sds.Application.Ortak;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;

namespace Sds.UnitTests.Sahte;

/// <summary>Servis testleri için bellek içi depolar ve öngörülebilir hash/token/saat.</summary>
public class SahteAltyapi : IKullaniciDeposu, ISifreTalebiDeposu, IGirisDenemesiDeposu, IBirimIs, ISifreHasher, ITokenUretici, IKurumDeposu, ISifreUretici
{
    public List<Fakulte> Fakulteler { get; } = [new Fakulte(VarsayilanKurum.FakulteAdi, VarsayilanKurum.FakulteId)];
    public List<Bolum> Bolumler { get; } = [new Bolum(VarsayilanKurum.FakulteId, VarsayilanKurum.BolumAdi, VarsayilanKurum.BolumId)];
    public int UretilenSifreSayisi { get; private set; }

    public List<Kullanici> Kullanicilar { get; } = [];
    public List<SifreSifirlamaTalebi> Talepler { get; } = [];
    public List<GirisDenemesi> Denemeler { get; } = [];
    public int KaydetSayisi { get; private set; }
    public SabitSaat Saat { get; } = new(new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero));

    public Kullanici KullaniciEkle(string eposta = "ali@selcuk.edu.tr", string sifre = "baslangic1", Rol rol = Rol.OgretimElemani)
    {
        var k = new Kullanici("Ali Deneme", eposta, "12345", null, rol, Hashle(sifre), bolumId: Kullanici.BolumGerekirMi(rol) ? VarsayilanKurum.BolumId : null);
        Kullanicilar.Add(k);
        return k;
    }

    // IKullaniciDeposu
    public Task<Kullanici?> IdIleGetirAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Kullanicilar.FirstOrDefault(k => k.Id == id));

    public Task<Kullanici?> EpostaIleGetirAsync(string normalEposta, CancellationToken ct = default) =>
        Task.FromResult(Kullanicilar.FirstOrDefault(k => k.Eposta == normalEposta));

    public Task<IReadOnlyList<Kullanici>> IdlerleGetirAsync(IReadOnlyCollection<Guid> idler, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Kullanici>>(Kullanicilar.Where(k => idler.Contains(k.Id)).ToList());

    public Task<IReadOnlyList<Kullanici>> TumuAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Kullanici>>(Kullanicilar.ToList());

    public Task<IReadOnlyList<Kullanici>> BolumunKullanicilariAsync(Guid bolumId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Kullanici>>(Kullanicilar.Where(k => k.BolumId == bolumId).ToList());

    public Task<bool> HerhangiBiriVarMiAsync(CancellationToken ct = default) => Task.FromResult(Kullanicilar.Count > 0);

    public void Ekle(Kullanici kullanici) => Kullanicilar.Add(kullanici);

    // ISifreTalebiDeposu (Kullanici gezinti özelliği EF'in Include'unu taklit etmek için yansımayla doldurulur)
    public Task<SifreSifirlamaTalebi?> GetirAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Talepler.Where(t => t.Id == id).Select(Doldur).FirstOrDefault());

    public Task<bool> BekleyenVarMiAsync(Guid kullaniciId, CancellationToken ct = default) =>
        Task.FromResult(Talepler.Any(t => t.KullaniciId == kullaniciId && t.Durum == TalepDurumu.Bekleyen));

    public Task<IReadOnlyList<SifreSifirlamaTalebi>> ListeleAsync(TalepDurumu durum, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SifreSifirlamaTalebi>>(
            Talepler.Where(t => t.Durum == durum).OrderByDescending(t => t.Tarih).Select(Doldur).ToList());

    public void Ekle(SifreSifirlamaTalebi talep) => Talepler.Add(talep);

    private SifreSifirlamaTalebi Doldur(SifreSifirlamaTalebi t)
    {
        typeof(SifreSifirlamaTalebi).GetProperty(nameof(SifreSifirlamaTalebi.Kullanici))!
            .SetValue(t, Kullanicilar.Single(k => k.Id == t.KullaniciId));
        return t;
    }

    // IGirisDenemesiDeposu
    public Task<GirisDenemesi?> GetirAsync(string eposta, CancellationToken ct = default) =>
        Task.FromResult(Denemeler.FirstOrDefault(d => d.Eposta == eposta));

    public void Ekle(GirisDenemesi deneme) => Denemeler.Add(deneme);

    public void Sil(GirisDenemesi deneme) => Denemeler.Remove(deneme);

    // IBirimIs
    public Task KaydetAsync(CancellationToken ct = default)
    {
        KaydetSayisi++;
        return Task.CompletedTask;
    }

    // ISifreHasher
    public string Hashle(string sifre) => "hash:" + sifre;

    public bool Dogrula(string hash, string sifre) => hash == Hashle(sifre);

    // IKurumDeposu
    public Task<Fakulte?> FakulteAsync(CancellationToken ct = default) => Task.FromResult(Fakulteler.FirstOrDefault());

    public Task<IReadOnlyList<Bolum>> BolumlerAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Bolum>>(Bolumler.ToList());

    public Task<Bolum?> BolumAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Bolumler.FirstOrDefault(b => b.Id == id));

    public void Ekle(Fakulte fakulte) => Fakulteler.Add(fakulte);

    public void Ekle(Bolum bolum) => Bolumler.Add(bolum);

    // ISifreUretici: kurala uyan, her çağrıda farklı ve öngörülebilir şifre
    public string GeciciSifre() => $"Gecici.Sifre{++UretilenSifreSayisi:00}";

    // ITokenUretici
    public TokenBilgisi Uret(Kullanici kullanici) =>
        new($"token:{kullanici.Id}:{kullanici.MustChangePassword}", Saat.GetUtcNow().AddHours(8));
}

public class SabitSaat(DateTimeOffset simdi) : TimeProvider
{
    public DateTimeOffset Simdi { get; set; } = simdi;

    public override DateTimeOffset GetUtcNow() => Simdi;
}
