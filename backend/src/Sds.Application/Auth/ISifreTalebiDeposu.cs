using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

public interface ISifreTalebiDeposu
{
    /// <summary>Talebi kullanıcısıyla birlikte getirir.</summary>
    Task<SifreSifirlamaTalebi?> GetirAsync(Guid id, CancellationToken ct = default);

    Task<bool> BekleyenVarMiAsync(Guid kullaniciId, CancellationToken ct = default);

    /// <summary>Verilen durumdaki talepleri kullanıcılarıyla birlikte, en yeni önce olacak şekilde getirir.</summary>
    Task<IReadOnlyList<SifreSifirlamaTalebi>> ListeleAsync(TalepDurumu durum, CancellationToken ct = default);

    void Ekle(SifreSifirlamaTalebi talep);
}
