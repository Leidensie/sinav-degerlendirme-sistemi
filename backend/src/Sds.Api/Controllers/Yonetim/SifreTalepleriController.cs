using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.Auth;
using Sds.Domain.Kullanicilar;

namespace Sds.Api.Controllers.Yonetim;

[ApiController]
[Route("api/yonetim/sifre-talepleri")]
[Authorize(Policy = Politikalar.Yonetici)]
public class SifreTalepleriController(SifreTalepServisi servis) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<SifreTalebiDto>> Listele([FromQuery] TalepDurumu durum, CancellationToken ct) =>
        servis.ListeleAsync(durum, ct);

    [HttpPost("{id:guid}/onayla")]
    public Task<SifreTalebiDto> Onayla(Guid id, CancellationToken ct) => servis.OnaylaAsync(id, User.KullaniciId(), ct);

    [HttpPost("{id:guid}/reddet")]
    public Task<SifreTalebiDto> Reddet(Guid id, CancellationToken ct) => servis.ReddetAsync(id, User.KullaniciId(), ct);
}
