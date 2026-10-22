using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

public interface IGirisDenemesiDeposu
{
    Task<GirisDenemesi?> GetirAsync(string eposta, CancellationToken ct = default);

    void Ekle(GirisDenemesi deneme);

    void Sil(GirisDenemesi deneme);
}
