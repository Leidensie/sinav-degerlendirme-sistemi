using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.Dersler;

namespace Sds.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Policy = Politikalar.OgretimUyesi)]
public class DerslerController(DersServisi servis) : ControllerBase
{
    /// <summary>Ders panosundaki yıl seçici: güncel yıl/dönem ve seçilebilecek yıllar.</summary>
    [HttpGet("akademik-yillar")]
    public Task<AkademikYillarDto> AkademikYillar(CancellationToken ct) => servis.AkademikYillarAsync(User.KullaniciId(), ct);

    /// <summary>Giriş yapan öğretim üyesinin verilen akademik yıldaki dersleri.</summary>
    [HttpGet("dersler")]
    public Task<IReadOnlyList<DersOzetiDto>> Listele([FromQuery] string? yil, CancellationToken ct) =>
        servis.ListeleAsync(User.KullaniciId(), yil, ct);

    [HttpPost("dersler")]
    public async Task<CreatedAtActionResult> Olustur(DersOlusturIstegi istek, CancellationToken ct)
    {
        var ders = await servis.OlusturAsync(User.KullaniciId(), istek, ct);
        return CreatedAtAction(nameof(Detay), new { dersId = ders.Id }, ders);
    }

    [HttpGet("dersler/{dersId:guid}")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<DersDetayDto> Detay(Guid dersId, CancellationToken ct) => servis.DetayAsync(dersId, ct);
}
