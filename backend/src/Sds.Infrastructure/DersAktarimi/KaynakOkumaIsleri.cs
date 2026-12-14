using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Sds.Application.DersAktarimi;
using Sds.Domain;

namespace Sds.Infrastructure.DersAktarimi;

/// <inheritdoc cref="IKaynakOkumaIsleri"/>
public sealed class KaynakOkumaIsleri(TimeProvider saat, ILogger<KaynakOkumaIsleri> log) : IKaynakOkumaIsleri
{
    /// <summary>Biten bir okumanın verisi bu süre saklanır (önizle → uygula için yeter).</summary>
    public static readonly TimeSpan Omur = TimeSpan.FromMinutes(30);

    /// <summary>Bir okuma en fazla bu kadar sürebilir.</summary>
    public static readonly TimeSpan EnUzunSure = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<Guid, Is> isler = new();

    public KaynakOkumaDurumu Baslat(Guid bolumId, IDersVeriKaynagi kaynak, DersKaynagiIstegi istek, string etiket)
    {
        Temizle();
        lock (isler)
        {
            var calisan = isler.Values.FirstOrDefault(i => i.BolumId == bolumId && i.Kaynak.Kod == kaynak.Kod && i.Durum == OkumaDurumu.Calisiyor);
            if (calisan is not null)
            {
                return calisan.Anlik();
            }

            var yeni = new Is(Guid.NewGuid(), bolumId, kaynak, etiket, saat.GetUtcNow());
            isler[yeni.Id] = yeni;
            _ = Task.Run(() => CalistirAsync(yeni, istek));
            return yeni.Anlik();
        }
    }

    public KaynakOkumaDurumu? Durum(Guid isId, Guid bolumId) => Bul(isId, bolumId)?.Anlik();

    public KaynakOkumaSonucu? Sonuc(Guid isId, Guid bolumId) =>
        Bul(isId, bolumId) is { Durum: OkumaDurumu.Bitti, Veri: { } veri } i ? new KaynakOkumaSonucu(veri, i.Kaynak.Ad, veri.Etiket ?? i.Etiket) : null;

    private Is? Bul(Guid isId, Guid bolumId)
    {
        Temizle();
        return isler.TryGetValue(isId, out var i) && i.BolumId == bolumId ? i : null;
    }

    private async Task CalistirAsync(Is i, DersKaynagiIstegi istek)
    {
        using var iptal = new CancellationTokenSource(EnUzunSure);
        try
        {
            var veri = await i.Kaynak.OkuAsync(istek, new Ilerleme(i), iptal.Token);
            i.Veri = veri;
            i.Durum = OkumaDurumu.Bitti;
        }
        catch (IsKuraliHatasi e)
        {
            i.Hata = e.Message;
            i.Durum = OkumaDurumu.Hata;
        }
        catch (OperationCanceledException)
        {
            i.Hata = $"{i.Kaynak.Ad} {EnUzunSure.TotalMinutes:0} dakikada okunamadı. Daha sonra yeniden deneyin ya da ders verisini Excel şablonuyla aktarın.";
            i.Durum = OkumaDurumu.Hata;
        }
        catch (Exception e)
        {
            log.LogError(e, "{Kaynak} okunurken beklenmeyen hata", i.Kaynak.Kod);
            i.Hata = $"{i.Kaynak.Ad} okunurken beklenmeyen bir hata oldu. Ders verisini Excel şablonuyla aktarabilirsiniz.";
            i.Durum = OkumaDurumu.Hata;
        }
    }

    private void Temizle()
    {
        var sinir = saat.GetUtcNow() - Omur;
        foreach (var (id, i) in isler)
        {
            if (i.Durum != OkumaDurumu.Calisiyor && i.Baslangic < sinir)
            {
                isler.TryRemove(id, out _);
            }
        }
    }

    private sealed class Is(Guid id, Guid bolumId, IDersVeriKaynagi kaynak, string etiket, DateTimeOffset baslangic)
    {
        private volatile int durum = (int)OkumaDurumu.Calisiyor;
        private int kontrol;
        private int toplam;

        public Guid Id => id;

        public Guid BolumId => bolumId;

        public IDersVeriKaynagi Kaynak => kaynak;

        public string Etiket => etiket;

        public DateTimeOffset Baslangic => baslangic;

        public OkumaDurumu Durum
        {
            get => (OkumaDurumu)durum;
            set => durum = (int)value;
        }

        public DersVerisi? Veri { get; set; }

        public string? Hata { get; set; }

        public void Bildir(KaynakIlerlemesi i)
        {
            Volatile.Write(ref toplam, i.Toplam);
            Volatile.Write(ref kontrol, i.Kontrol);
        }

        public KaynakOkumaDurumu Anlik() =>
            new(id, kaynak.Ad, Durum, Volatile.Read(ref kontrol), Volatile.Read(ref toplam), Durum == OkumaDurumu.Hata ? Hata : null);
    }

    /// <summary>Senkron ilerleme (Progress&lt;T&gt; gibi bağlama göndermez; sıra korunur).</summary>
    private sealed class Ilerleme(Is i) : IProgress<KaynakIlerlemesi>
    {
        public void Report(KaynakIlerlemesi value) => i.Bildir(value);
    }
}
