using Sds.Application.Ortak;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Eslestirme;
using Sds.Domain.Ogrenciler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Eslestirme;

/// <summary>
/// Sihirbazın 3. adımı (GEREKSINIMLER §7.3). Her işlem taslağa hemen yazılır ("Bekleyen Eşleştirmeler" sayfa yenilense de durur);
/// "İleri" (<see cref="TamamlaAsync"/>) sınav öğrencilerini oluşturur.
/// </summary>
public class EslestirmeServisi(ISinavDeposu sinavlar, IBirimIs birimIs, TimeProvider saat)
{
    public async Task<EslestirmeDto> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        Dto(await sinavlar.GetirVeyaHataAsync(dersId, tur, ct));

    public Task<EslestirmeDto> EslestirAsync(Guid dersId, SinavTuru tur, EslestirIstegi istek, CancellationToken ct = default)
    {
        if (istek.Ciftler is not { Count: > 0 } ciftler)
        {
            throw new IsKuraliHatasi("Eşleştirilecek kayıt seçilmedi.");
        }

        return DegistirAsync(dersId, tur, (s, z) =>
        {
            foreach (var c in ciftler)
            {
                s.Eslestir(c.OptikId, c.ListeId, istek.Kaynak, z);
            }
        }, ct);
    }

    public Task<EslestirmeDto> CozAsync(Guid dersId, SinavTuru tur, EslesmeCozIstegi istek, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.EslesmeyiCoz(istek.OptikId, z), ct);

    public Task<EslestirmeDto> GozArdiAsync(Guid dersId, SinavTuru tur, GozArdiIstegi istek, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.GozArdiEt(istek.OptikIdleri ?? [], istek.ListeIdleri ?? [], istek.GozArdi, z), ct);

    public Task<EslestirmeDto> KitapcikSecAsync(Guid dersId, SinavTuru tur, KitapcikSecIstegi istek, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.KitapcikSec(istek.OptikId, string.IsNullOrWhiteSpace(istek.Kitapcik) ? null : istek.Kitapcik, z), ct);

    public Task<EslestirmeDto> SifirlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.EslestirmeyiSifirla(z), ct);

    public Task<EslestirmeDto> TamamlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.EslestirmeyiTamamla(z), ct);

    private async Task<EslestirmeDto> DegistirAsync(Guid dersId, SinavTuru tur, Action<Sinav, DateTimeOffset> islem, CancellationToken ct)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        islem(sinav, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return Dto(sinav);
    }

    private static EslestirmeDto Dto(Sinav s)
    {
        var optik = s.EslestirmeBaslatildi ? s.OgrenciOptikKayitlari : [];
        var liste = s.EslestirmeBaslatildi ? s.EtkinListe : [];
        var listeById = liste.ToDictionary(l => l.Id);
        var optikByListe = optik.Where(o => o.EslesenListeOgrenciId is not null).ToDictionary(o => o.EslesenListeOgrenciId!.Value);
        var hataliSatirlar = s.OptikDosyasi?.HataliSatirlar ?? [];
        var hataliNo = hataliSatirlar.Where(h => h.OgrenciNo is not null)
            .GroupBy(h => h.OgrenciNo!)
            .ToDictionary(g => g.Key, g => g.First().SatirNo);

        var oneriler = s.Oneriler()
            .Select(o =>
            {
                var (optikNo, listeNo) = (optik.First(k => k.Id == o.OptikId).OgrenciNo, listeById[o.ListeId].OgrenciNo);
                return new EslesmeOnerisiDto(
                    o.OptikId,
                    o.ListeId,
                    o.Tur,
                    o.Tur switch
                    {
                        OneriTuru.BenzerNumara => BenzerNumaraKurali.FarkliHane(optikNo, listeNo),
                        OneriTuru.OkunamayanHane => BenzerNumaraKurali.JokerHane(optikNo, listeNo),
                        _ => null,
                    });
            })
            .ToList();

        var optikDto = optik.Select(o =>
        {
            var etkin = s.EtkinKitapcik(o);
            var eslesen = o.EslesenListeOgrenciId is { } id ? listeById.GetValueOrDefault(id) : null;
            return new EslestirmeOptikDto(
                o.Id,
                o.SatirNo,
                o.OgrenciNo,
                o.NumaraBos,
                o.AdSoyad,
                o.Kitapcik,
                o.SeciliKitapcik,
                etkin,
                s.KitapcikSayisi > 1 && Kitapciklar.Etkin(o.Kitapcik, null, s.KitapcikSayisi) is null,
                o.EslesenListeOgrenciId,
                o.EslesmeKaynagi,
                o.GozArdi,
                eslesen is not null && !AdSoyadKurali.UyumluMu(o.AdSoyad, eslesen.AdSoyad));
        }).ToList();

        var listeDto = liste.Select(l =>
        {
            var eslesenOptik = optikByListe.GetValueOrDefault(l.Id);
            return new EslestirmeListeDto(
                l.Id,
                l.DosyaSira,
                l.SatirNo,
                l.OgrenciNo,
                l.AdSoyad,
                eslesenOptik?.Id,
                l.GozArdi,
                eslesenOptik is null && hataliNo.TryGetValue(l.OgrenciNo, out var satir) ? satir : null);
        }).ToList();

        var sayilar = new EslestirmeSayilari(
            optikDto.Count,
            optikDto.Count(o => o.EslesenListeId is null && !o.GozArdi),
            optikDto.Count(o => o.GozArdi),
            listeDto.Count,
            listeDto.Count(l => l.EslesenOptikId is null && !l.GozArdi),
            listeDto.Count(l => l.GozArdi),
            optikByListe.Count,
            oneriler.Count);

        return new EslestirmeDto(
            SinavEslemesi.Dto(s),
            optikDto,
            listeDto,
            oneriler,
            hataliSatirlar,
            Kitapciklar.Harfler(s.KitapcikSayisi),
            sayilar,
            s.EslestirmeBaslatildi ? s.EslestirmeTamamlanmaHatalari() : ["Önce cevap anahtarı adımını tamamlayın."],
            s.EslestirmeTamam);
    }
}
