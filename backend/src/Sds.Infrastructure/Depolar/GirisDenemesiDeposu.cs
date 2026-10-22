using Sds.Application.Auth;
using Sds.Domain.Kullanicilar;
using Sds.Infrastructure.Veritabani;

namespace Sds.Infrastructure.Depolar;

public class GirisDenemesiDeposu(SdsDbContext db) : IGirisDenemesiDeposu
{
    public async Task<GirisDenemesi?> GetirAsync(string eposta, CancellationToken ct = default) =>
        await db.GirisDenemeleri.FindAsync([eposta], ct);

    public void Ekle(GirisDenemesi deneme) => db.GirisDenemeleri.Add(deneme);

    public void Sil(GirisDenemesi deneme) => db.GirisDenemeleri.Remove(deneme);
}
