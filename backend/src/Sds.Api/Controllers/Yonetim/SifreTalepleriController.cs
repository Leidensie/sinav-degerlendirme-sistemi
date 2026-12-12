using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.Auth;
using Sds.Domain.Kullanicilar;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers.Yonetim;

/// <summary>Dekanlığa düşen şifre talepleri: bölüm başkanları ve diğer Dekanlık hesapları (öğretim elemanlarınınki bölüm başkanına düşer).</summary>
[ApiController]
[Route("api/yonetim/sifre-talepleri")]
[Authorize(Policy = Politikalar.Dekanlik)]
public class SifreTalepleriController(SifreTalepServisi servis) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<SifreTalebiDto>> Listele([FromQuery] TalepDurumu durum, CancellationToken ct) =>
        servis.ListeleAsync(TalepKapsami.Dekanlik(User.KullaniciId()), durum, ct);

    [Islem(IslemTuru.SifreSifirlama, "Şifre talebi onaylandı, geçici şifre üretildi")]
    [HttpPost("{id:guid}/onayla")]
    public Task<SifreTalebiOnayDto> Onayla(Guid id, CancellationToken ct) => servis.OnaylaAsync(TalepKapsami.Dekanlik(User.KullaniciId()), id, ct);

    [Islem(IslemTuru.SifreTalebi, "Şifre talebi reddedildi")]
    [HttpPost("{id:guid}/reddet")]
    public Task<SifreTalebiDto> Reddet(Guid id, CancellationToken ct) => servis.ReddetAsync(TalepKapsami.Dekanlik(User.KullaniciId()), id, ct);
}
