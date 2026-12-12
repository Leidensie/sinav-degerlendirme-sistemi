using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.IslemKayitlari;
using Sds.Application.Raporlar;
using Sds.Domain.IslemKayitlari;
using Sds.Domain.Raporlar;

namespace Sds.Api.Controllers;

/// <summary>Raporların bölüm başkanlığına gönderilmesi (GEREKSINIMLER-v2 §4).</summary>
[ApiController]
[Route("api")]
public class RaporlarController(RaporGonderimServisi servis, IslemBaglami baglam) : ControllerBase
{
    /// <summary>Dersin raporlarının durumu (eğitmen ve yardımcı görür).</summary>
    [HttpGet("dersler/{dersId:guid}/raporlar")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<IReadOnlyList<RaporDurumuDto>> DersinRaporlari(Guid dersId, CancellationToken ct) => servis.DersinRaporlariAsync(dersId, ct);

    /// <summary>Yalnız dersin eğitmeni gönderir; yardımcı gönderemez.</summary>
    [Islem(IslemTuru.RaporGonderme, "Rapor bölüm başkanlığına gönderildi")]
    [HttpPost("dersler/{dersId:guid}/raporlar/gonder")]
    [Authorize(Policy = Politikalar.DersSorumlusu)]
    public Task<RaporDurumuDto> Gonder(Guid dersId, RaporGonderIstegi istek, CancellationToken ct)
    {
        baglam.Ekle(istek.Tur == RaporTuru.DonemDegerlendirmesi ? "Dönem değerlendirmesi" : "Sınav analizi");
        return servis.GonderAsync(dersId, User.KullaniciId(), istek, ct);
    }

    [HttpGet("bolumler/{bolumId:guid}/raporlar")]
    [Authorize(Policy = Politikalar.BolumBaskani)]
    public Task<IReadOnlyList<GonderilenRaporDto>> BolumRaporlari(Guid bolumId, CancellationToken ct) => servis.GonderilmislerAsync(bolumId, ct);

    [Islem(IslemTuru.RaporRevizyon, "Rapor için revizyon istendi")]
    [HttpPost("bolumler/{bolumId:guid}/raporlar/{raporId:guid}/revizyon")]
    [Authorize(Policy = Politikalar.BolumBaskani)]
    public async Task<GonderilenRaporDto> Revizyon(Guid bolumId, Guid raporId, RevizyonIstegi istek, CancellationToken ct)
    {
        var rapor = await servis.RevizyonIsteAsync(bolumId, raporId, User.KullaniciId(), istek, ct);
        baglam.Ekle($"{rapor.DersKodu} {(rapor.SinavTuru is { } t ? Domain.Dersler.DersSilmeKurali.SinavTuruAdi(t) + " analizi" : "dönem değerlendirmesi")}");
        return rapor;
    }

    /// <summary>Dekanlık fakültedeki tüm gönderilmiş raporları görür (revizyon isteyemez).</summary>
    [HttpGet("yonetim/raporlar")]
    [Authorize(Policy = Politikalar.Dekanlik)]
    public Task<IReadOnlyList<GonderilenRaporDto>> FakulteRaporlari(CancellationToken ct) => servis.GonderilmislerAsync(null, ct);
}
