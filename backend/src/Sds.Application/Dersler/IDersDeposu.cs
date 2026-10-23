using Sds.Domain.Dersler;

namespace Sds.Application.Dersler;

public interface IDersDeposu
{
    /// <summary>Dersi akademik dönemi ve eğitmenleriyle birlikte getirir.</summary>
    Task<Ders?> GetirAsync(Guid id, CancellationToken ct = default);

    /// <summary>Kullanıcının eğitmen olduğu, verilen akademik yıldaki (iki dönem) dersler, akademik dönemleriyle.</summary>
    Task<IReadOnlyList<Ders>> EgitmeninDersleriAsync(Guid kullaniciId, string yil, CancellationToken ct = default);

    /// <summary>Kullanıcının eğitmen olduğu derslerin bulunduğu akademik yıllar ("2026-2027").</summary>
    Task<IReadOnlyList<string>> EgitmeninYillariAsync(Guid kullaniciId, CancellationToken ct = default);

    /// <summary><paramref name="normalKod"/> <see cref="DersKodu.Normallestir"/> ile normalleştirilmiş olmalıdır.</summary>
    Task<bool> KodVarMiAsync(Guid akademikDonemId, string normalKod, CancellationToken ct = default);

    Task<bool> EgitmenMiAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default);

    void Ekle(Ders ders);
}

public interface IAkademikDonemDeposu
{
    Task<AkademikDonem?> GetirAsync(string yil, Donem donem, CancellationToken ct = default);

    void Ekle(AkademikDonem donem);
}
