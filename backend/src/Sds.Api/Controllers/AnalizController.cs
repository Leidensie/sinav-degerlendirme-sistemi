using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sds.Api.Kimlik;
using Sds.Application.Analiz;
using Sds.Application.Raporlama;
using Sds.Domain.Dersler;

namespace Sds.Api.Controllers;

/// <summary>Sınav Başarı Analiz Raporu (GEREKSINIMLER §9.1); yalnızca tamamlanmış sınavda.</summary>
[ApiController]
[Route("api/dersler/{dersId:guid}/sinavlar/{tur}/analiz")]
[Authorize(Policy = Politikalar.DersErisimi)]
public class AnalizController(SinavAnalizServisi analiz, SinavFormuServisi form) : ControllerBase
{
    [HttpGet]
    public Task<SinavAnaliziDto> Getir(Guid dersId, SinavTuru tur, CancellationToken ct) => analiz.GetirAsync(dersId, tur, ct);

    [HttpGet("excel")]
    public async Task<FileContentResult> Excel(Guid dersId, SinavTuru tur, CancellationToken ct)
    {
        var rapor = await analiz.ExcelAsync(dersId, tur, ct);
        return File(rapor.Icerik, rapor.IcerikTuru, rapor.DosyaAdi);
    }

    /// <summary>Resmi TF-BM-SBA-01 formu (Analiz, Liste, İOK Kağıt); çoktan seçmeli ve açık uçlu sınavda.</summary>
    /// <param name="kagit">İOK sayfasında her gruptan kağıt sayısı (1–10).</param>
    [HttpGet("resmi-form")]
    public async Task<FileContentResult> ResmiForm(Guid dersId, SinavTuru tur, [FromQuery] int kagit = 1, CancellationToken ct = default)
    {
        var rapor = await form.ExcelAsync(dersId, tur, kagit, ct);
        return File(rapor.Icerik, rapor.IcerikTuru, rapor.DosyaAdi);
    }

    /// <summary>İyi / Orta / Kötü kağıtlar (GEREKSINIMLER-v2 §6); iki sınav formatında da.</summary>
    [HttpGet("kagitlar")]
    public Task<IokKagitlariDto> Kagitlar(Guid dersId, SinavTuru tur, [FromQuery] int kagit = 1, CancellationToken ct = default) =>
        form.KagitlarAsync(dersId, tur, kagit, ct);

    [HttpGet("kagitlar/excel")]
    public async Task<FileContentResult> KagitlarExcel(Guid dersId, SinavTuru tur, [FromQuery] int kagit = 1, CancellationToken ct = default)
    {
        var rapor = await form.KagitlarExcelAsync(dersId, tur, kagit, ct);
        return File(rapor.Icerik, rapor.IcerikTuru, rapor.DosyaAdi);
    }
}
