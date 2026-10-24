using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.Analiz;
using Sds.Domain.Dersler;

namespace Sds.Api.Controllers;

/// <summary>Sınav Başarı Analiz Raporu (GEREKSINIMLER §9.1); yalnızca tamamlanmış sınavda.</summary>
[ApiController]
[Route("api/dersler/{dersId:guid}/sinavlar/{tur}/analiz")]
[Authorize(Policy = Politikalar.DersErisimi)]
public class AnalizController(SinavAnalizServisi analiz) : ControllerBase
{
    [HttpGet]
    public Task<SinavAnaliziDto> Getir(Guid dersId, SinavTuru tur, CancellationToken ct) => analiz.GetirAsync(dersId, tur, ct);

    [HttpGet("excel")]
    public async Task<FileContentResult> Excel(Guid dersId, SinavTuru tur, CancellationToken ct)
    {
        var rapor = await analiz.ExcelAsync(dersId, tur, ct);
        return File(rapor.Icerik, rapor.IcerikTuru, rapor.DosyaAdi);
    }
}
