using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Altyapi;
using Sds.Api.Kimlik;
using Sds.Application.Dersler;
using Sds.Domain.IslemKayitlari;

namespace Sds.Api.Controllers;

/// <summary>Ders panosu ve ders sayfası (öğretim elemanı ve yardımcı). Ders açma/düzenleme/silme bölüm başkanınındır (<see cref="Kurum.BolumController"/>).</summary>
[ApiController]
[Route("api")]
public class DerslerController(DersServisi servis) : ControllerBase
{
    /// <summary>Ders panosundaki yıl seçici: güncel yıl/dönem ve seçilebilecek yıllar.</summary>
    [HttpGet("akademik-yillar")]
    [Authorize(Policy = Politikalar.DersPanosu)]
    public Task<AkademikYillarDto> AkademikYillar(CancellationToken ct) => servis.AkademikYillarAsync(User.KullaniciId(), ct);

    /// <summary>Giriş yapan kullanıcının eğitmen ya da yardımcı olduğu, verilen akademik yıldaki dersler.</summary>
    [HttpGet("dersler")]
    [Authorize(Policy = Politikalar.DersPanosu)]
    public Task<IReadOnlyList<DersOzetiDto>> Listele([FromQuery] string? yil, CancellationToken ct) =>
        servis.ListeleAsync(User.KullaniciId(), yil, ct);

    [HttpGet("dersler/{dersId:guid}")]
    [Authorize(Policy = Politikalar.DersErisimi)]
    public Task<DersDetayDto> Detay(Guid dersId, CancellationToken ct) => servis.DetayAsync(dersId, User.KullaniciId(), ct);

    /// <summary>Dersin eğitmeninin atayabileceği yardımcılar (bölümün aktif yardımcı öğretim elemanları).</summary>
    [HttpGet("dersler/{dersId:guid}/yardimci-adaylari")]
    [Authorize(Policy = Politikalar.DersSorumlusu)]
    public Task<IReadOnlyList<YardimciAdayiDto>> YardimciAdaylari(Guid dersId, CancellationToken ct) => servis.YardimciAdaylariAsync(dersId, ct);

    [Islem(IslemTuru.YardimciAtama, "Derse yardımcı öğretim elemanı atandı")]
    [HttpPost("dersler/{dersId:guid}/yardimcilar")]
    [Authorize(Policy = Politikalar.DersSorumlusu)]
    public Task<IReadOnlyList<EgitmenDto>> YardimciEkle(Guid dersId, YardimciIstegi istek, CancellationToken ct) =>
        servis.YardimciEkleAsync(dersId, istek.KullaniciId, User.KullaniciId(), ct);

    [Islem(IslemTuru.YardimciAtama, "Yardımcının ders yetkisi kaldırıldı")]
    [HttpDelete("dersler/{dersId:guid}/yardimcilar/{kullaniciId:guid}")]
    [Authorize(Policy = Politikalar.DersSorumlusu)]
    public Task<IReadOnlyList<EgitmenDto>> YardimciCikar(Guid dersId, Guid kullaniciId, CancellationToken ct) =>
        servis.YardimciCikarAsync(dersId, kullaniciId, ct);
}
