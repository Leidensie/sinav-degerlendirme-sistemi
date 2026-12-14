using Sds.Application.DersAktarimi;

namespace Sds.IntegrationTests.Altyapi;

/// <summary>Bologna sitesi yerine sabit veri döner (ilerleme bildirir); <see cref="Hata"/> verilirse onu fırlatır.</summary>
public sealed class SahteBolognaKaynagi : IDersVeriKaynagi
{
    public string Kod => DersVeriKaynaklari.BolognaWeb;

    public string Ad => "Bologna sitesi";

    public DersVerisi Veri { get; set; } = new([], [], [], [], []);

    public Exception? Hata { get; set; }

    public DersKaynagiIstegi? SonIstek { get; private set; }

    public Task<DersVerisi> OkuAsync(DersKaynagiIstegi istek, IProgress<KaynakIlerlemesi>? ilerleme = null, CancellationToken ct = default)
    {
        SonIstek = istek;
        if (Hata is not null)
        {
            throw Hata;
        }

        for (var i = 0; i <= Veri.Dersler.Count; i++)
        {
            ilerleme?.Report(new KaynakIlerlemesi(i, Veri.Dersler.Count));
        }

        return Task.FromResult(Veri);
    }
}
