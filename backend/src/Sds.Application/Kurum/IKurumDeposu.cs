using Sds.Domain.Kurum;

namespace Sds.Application.Kurum;

public interface IKurumDeposu
{
    /// <summary>Sistemdeki (ilk) fakülte; yoksa boş.</summary>
    Task<Fakulte?> FakulteAsync(CancellationToken ct = default);

    Task<IReadOnlyList<Bolum>> BolumlerAsync(CancellationToken ct = default);

    Task<Bolum?> BolumAsync(Guid id, CancellationToken ct = default);

    void Ekle(Fakulte fakulte);

    void Ekle(Bolum bolum);
}
