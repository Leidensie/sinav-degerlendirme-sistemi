using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Application.Ortak;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Sinavlar;

namespace Sds.Application.OgrenmeCiktilari;

/// <summary>
/// Sihirbazın 5. adımı (GEREKSINIMLER §7.5, §7.6): kitapçık soru eşleştirmesi, öğrenme çıktıları ve matris, sınavın tamamlanması.
/// <para>
/// Çıktının kimliği metinden bağımsızdır: katalogdan gelen çıktı aynı kimliği kullanır, metni düzeltilse de değişmez (katalogdaki metin
/// en son kaydedilen olur); yeni eklenen çıktı yeni kimlik alır. Her sınav metnin o anki halini kendi kaydına yazar.
/// </para>
/// </summary>
public class OgrenmeCiktisiServisi(
    ISinavDeposu sinavlar,
    IDersDeposu dersler,
    IOgrenmeCiktisiDeposu ciktilar,
    IOgrenmeCiktisiKaynagi kaynak,
    SistemAyarlari ayarlar,
    IBirimIs birimIs,
    TimeProvider saat)
{
    public async Task<OgrenmeCiktilariDto> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var (ders, sinav) = await DersVeSinavAsync(dersId, tur, ct);
        return Dto(ders, sinav);
    }

    public async Task<OgrenmeCiktilariDto> KitapcikEslemesiKaydetAsync(Guid dersId, SinavTuru tur, KitapcikEslemesiIstegi istek, CancellationToken ct = default)
    {
        var (ders, sinav) = await DersVeSinavAsync(dersId, tur, ct);
        sinav.KitapcikEslemesiniKaydet(istek.Eslemeler ?? new Dictionary<string, IReadOnlyList<int>>(), saat.GetUtcNow(), istek.SikEslemeleri);
        await birimIs.KaydetAsync(ct);
        return Dto(ders, sinav);
    }

    public async Task<OgrenmeCiktilariDto> KitapcikEslemesiSifirlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var (ders, sinav) = await DersVeSinavAsync(dersId, tur, ct);
        sinav.KitapcikEslemesiniSifirla(saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return Dto(ders, sinav);
    }

    public async Task<OgrenmeCiktilariDto> CiktilariKaydetAsync(
        Guid dersId, SinavTuru tur, Guid kullaniciId, CiktilarIstegi istek, CancellationToken ct = default)
    {
        var (ders, sinav) = await DersVeSinavAsync(dersId, tur, ct);
        var girdiler = istek.Ciktilar ?? [];
        var zaman = saat.GetUtcNow();

        var idler = girdiler.Select(g => g.OgrenmeCiktisiId).OfType<Guid>().Distinct().ToList();
        var katalog = (await ciktilar.IdlerleGetirAsync(idler, ct)).ToDictionary(c => c.Id);
        var domainGirdileri = new List<SinavCiktisiGirdisi>();
        foreach (var g in girdiler)
        {
            var aciklama = CiktiMetni.Denetle(g.Aciklama);
            OgrenmeCiktisi cikti;
            if (g.OgrenmeCiktisiId is { } id)
            {
                cikti = katalog.GetValueOrDefault(id) is { } c && c.DersKodu == ders.Kod
                    ? c
                    : throw new IsKuraliHatasi($"\"{aciklama}\" öğrenme çıktısı bu dersin çıktıları arasında bulunamadı.");
                cikti.MetniGuncelle(aciklama, zaman);
            }
            else
            {
                cikti = new OgrenmeCiktisi(ders.Kod, aciklama, kullaniciId, zaman);
                ciktilar.Ekle(cikti);
            }

            domainGirdileri.Add(new SinavCiktisiGirdisi(cikti.Id, aciklama, g.Sorular ?? []));
        }

        sinav.CiktilariKaydet(domainGirdileri, zaman);
        await birimIs.KaydetAsync(ct);
        return Dto(ders, sinav);
    }

    /// <summary>"Kaydet ve Analizi Gör": geçerli analiz eşikleri ve harf notu şeması sınava kopyalanır, sınav tamamlanır.</summary>
    public async Task<OgrenmeCiktilariDto> TamamlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var (ders, sinav) = await DersVeSinavAsync(dersId, tur, ct);
        var yonetmelik = await ayarlar.NotlandirmaYonetmeligiAsync(ct);
        sinav.Tamamla(await ayarlar.AnalizKurallariAsync(ct), yonetmelik.HarfSemasi, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return Dto(ders, sinav);
    }

    public async Task<SinavDto> DuzenlemeyeAcAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        sinav.DuzenlemeyeAc(saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return SinavEslemesi.Dto(sinav);
    }

    public async Task<IReadOnlyList<KaynakCiktisi>> KatalogAsync(Guid dersId, CancellationToken ct = default)
    {
        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        return await kaynak.DersinCiktilariAsync(ders.Kod, ct);
    }

    public async Task<IReadOnlyList<KopyaKaynagiDto>> KopyaKaynaklariAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var (ders, sinav) = await DersVeSinavAsync(dersId, tur, ct);
        return (await ciktilar.KopyaKaynaklariAsync(ders.Kod, sinav.Id, ct))
            .Select(k => new KopyaKaynagiDto(k.SinavId, k.Yil, k.Donem, k.Tur, k.SoruSayisi, k.SoruSayisi == sinav.SoruSayisi, k.Ciktilar))
            .ToList();
    }

    private async Task<(Ders Ders, Sinav Sinav)> DersVeSinavAsync(Guid dersId, SinavTuru tur, CancellationToken ct)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        return (ders, sinav);
    }

    private static OgrenmeCiktilariDto Dto(Ders ders, Sinav s)
    {
        var anahtarlar = s.Anahtarlar.OrderBy(a => a.Kitapcik).ToList();
        var aAnahtari = anahtarlar.FirstOrDefault(a => a.Kitapcik == "A")?.Sorular ?? [];
        var hazir = s.NotDuzenlemeTamam;
        return new OgrenmeCiktilariDto(
            SinavEslemesi.Dto(s),
            ders.Kod,
            hazir,
            s.Durum == SinavDurumu.Tamamlandi,
            s.SoruSayisi ?? 0,
            aAnahtari.Select(q => q.Puan).ToList(),
            s.KitapcikEslemesiGerekli,
            s.KitapcikEslemesiTamam,
            anahtarlar.Select(a => new KitapcikDto(
                a.Kitapcik,
                a.Sorular.Select(q => q.DogruSiklar).ToList(),
                a.Sorular.Select(q => q.Puan).ToList(),
                s.ASorulari(a.Kitapcik),
                s.SikEslemeleri(a.Kitapcik))).ToList(),
            s.KitapcikEslemeUyarilari(),
            s.SiraliCiktilar.Select(c => new SinavCiktisiDto(
                c.Id, c.OgrenmeCiktisiId, c.Sira, c.Kod, c.Aciklama, c.Sorular, c.Sorular.Where(q => q <= aAnahtari.Count).Sum(q => aAnahtari[q - 1].Puan))).ToList(),
            s.CiktiUyarilari(),
            s.Durum == SinavDurumu.Tamamlandi ? [] : s.TamamlanmaHatalari());
    }
}
