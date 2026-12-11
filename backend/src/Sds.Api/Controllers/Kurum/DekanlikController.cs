using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.Kurum;

namespace Sds.Api.Controllers.Kurum;

/// <summary>Dekanlık ekranları (GEREKSINIMLER-v2 §1): fakülte, bölümler, bölüm başkanları, akademik dönemler.</summary>
[ApiController]
[Route("api/yonetim")]
[Authorize(Policy = Politikalar.Dekanlik)]
public class DekanlikController(DekanlikServisi servis) : ControllerBase
{
    [HttpGet("fakulte")]
    public Task<FakulteDto> Fakulte(CancellationToken ct) => servis.FakulteAsync(ct);

    [HttpPut("fakulte")]
    public Task<FakulteDto> FakulteAdi(AdIstegi istek, CancellationToken ct) => servis.FakulteAdiAsync(istek, ct);

    [HttpGet("bolumler")]
    public Task<IReadOnlyList<BolumDto>> Bolumler(CancellationToken ct) => servis.BolumlerAsync(ct);

    [HttpPost("bolumler")]
    public Task<BolumDto> BolumEkle(AdIstegi istek, CancellationToken ct) => servis.BolumEkleAsync(istek, ct);

    [HttpPut("bolumler/{id:guid}")]
    public Task<BolumDto> BolumAdi(Guid id, AdIstegi istek, CancellationToken ct) => servis.BolumAdiAsync(id, istek, ct);

    [HttpGet("bolumler/{id:guid}/kullanicilar")]
    public Task<IReadOnlyList<KisiDto>> BolumKullanicilari(Guid id, CancellationToken ct) => servis.BolumKullanicilariAsync(id, ct);

    /// <summary>Bölüm başkanı atar (var olan kullanıcı ya da yeni hesap); yeni hesabın geçici şifresi yalnız bu yanıtta döner.</summary>
    [HttpPost("bolumler/{id:guid}/baskan")]
    public Task<BaskanAtandiDto> BaskanAta(Guid id, BaskanAtaIstegi istek, CancellationToken ct) => servis.BaskanAtaAsync(id, istek, ct);

    /// <summary>Yalnız bölüm başkanlarının şifresi; diğer kullanıcıları bölüm başkanı sıfırlar.</summary>
    [HttpPost("kullanicilar/{id:guid}/sifre-sifirla")]
    public Task<GeciciSifreDto> BaskanSifreSifirla(Guid id, CancellationToken ct) => servis.BaskanSifreSifirlaAsync(id, ct);

    [HttpGet("donemler")]
    public Task<IReadOnlyList<AkademikDonemDto>> Donemler(CancellationToken ct) => servis.DonemlerAsync(ct);

    [HttpPost("donemler")]
    public Task<AkademikDonemDto> DonemAc(DonemAcIstegi istek, CancellationToken ct) => servis.DonemAcAsync(istek, ct);

    /// <summary>Açık ↔ Kapalı, Kapalı → Arşiv (arşivlenen dönem salt okunur, geri açılmaz).</summary>
    [HttpPut("donemler/{id:guid}/durum")]
    public Task<AkademikDonemDto> DonemDurumu(Guid id, DonemDurumIstegi istek, CancellationToken ct) => servis.DonemDurumuAsync(id, istek, ct);
}
