using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.Kullanicilar;

namespace Sds.Api.Controllers.Yonetim;

/// <summary>Yönetim paneli › Kullanıcı İşlemleri (GEREKSINIMLER §11).</summary>
[ApiController]
[Route("api/yonetim")]
[Authorize(Policy = Politikalar.Yonetici)]
public class KullanicilarController(KullaniciYonetimServisi servis) : ControllerBase
{
    [HttpGet("kullanicilar")]
    public Task<IReadOnlyList<YonetimKullanicisiDto>> Listele(CancellationToken ct) => servis.ListeleAsync(ct);

    /// <summary>Öğretim üyesi ekler; varsayılan şifre (e-posta @ öncesi + personel no + "*") yanıtta döner, ilk girişte değiştirilir.</summary>
    [HttpPost("kullanicilar")]
    public Task<KullaniciEklendiDto> Ekle(KullaniciEkleIstegi istek, CancellationToken ct) => servis.EkleAsync(istek, ct);

    [HttpPut("kullanicilar/{id:guid}/roller")]
    public Task<YonetimKullanicisiDto> Roller(Guid id, RolIstegi istek, CancellationToken ct) =>
        servis.RolleriDegistirAsync(id, istek, User.KullaniciId(), ct);

    [HttpPost("kullanicilar/{id:guid}/pasiflestir")]
    public Task<YonetimKullanicisiDto> Pasiflestir(Guid id, CancellationToken ct) => servis.AktiflikAsync(id, false, User.KullaniciId(), ct);

    [HttpPost("kullanicilar/{id:guid}/aktiflestir")]
    public Task<YonetimKullanicisiDto> Aktiflestir(Guid id, CancellationToken ct) => servis.AktiflikAsync(id, true, User.KullaniciId(), ct);

    /// <summary>Bir akademik yılın tüm dersleri ve eğitmenleri (eğitmen ataması için).</summary>
    [HttpGet("dersler")]
    public Task<YonetimDersleriDto> Dersler([FromQuery] string? yil, CancellationToken ct) => servis.DerslerAsync(yil, ct);

    [HttpPost("dersler/{dersId:guid}/egitmenler")]
    public Task<YonetimDersiDto> EgitmenEkle(Guid dersId, EgitmenIstegi istek, CancellationToken ct) =>
        servis.EgitmenEkleAsync(dersId, istek.KullaniciId, ct);

    [HttpDelete("dersler/{dersId:guid}/egitmenler/{kullaniciId:guid}")]
    public Task<YonetimDersiDto> EgitmenCikar(Guid dersId, Guid kullaniciId, CancellationToken ct) =>
        servis.EgitmenCikarAsync(dersId, kullaniciId, ct);
}
