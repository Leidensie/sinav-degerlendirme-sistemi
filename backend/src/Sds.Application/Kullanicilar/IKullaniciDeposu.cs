using Sds.Domain.Kullanicilar;

namespace Sds.Application.Kullanicilar;

public interface IKullaniciDeposu
{
    Task<Kullanici?> IdIleGetirAsync(Guid id, CancellationToken ct = default);

    /// <summary><paramref name="normalEposta"/> <see cref="EpostaKurali.Normallestir"/> ile normalleştirilmiş olmalıdır.</summary>
    Task<Kullanici?> EpostaIleGetirAsync(string normalEposta, CancellationToken ct = default);

    Task<IReadOnlyList<Kullanici>> IdlerleGetirAsync(IReadOnlyCollection<Guid> idler, CancellationToken ct = default);

    Task<IReadOnlyList<Kullanici>> TumuAsync(CancellationToken ct = default);

    Task<IReadOnlyList<Kullanici>> BolumunKullanicilariAsync(Guid bolumId, CancellationToken ct = default);

    Task<bool> HerhangiBiriVarMiAsync(CancellationToken ct = default);

    void Ekle(Kullanici kullanici);
}
