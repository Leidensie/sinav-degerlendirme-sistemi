using Microsoft.AspNetCore.Mvc;
using Sds.Application.YapayZeka;

namespace Sds.Api.Controllers;

/// <summary>Yapay zeka servisinin durumu (GEREKSINIMLER §12): arayüz "Yapay Zeka Yorumu" kartını buna göre "Yakında" gösterir.</summary>
[ApiController]
[Route("api/yapay-zeka")]
public class YapayZekaController(IYapayZekaServisi servis) : ControllerBase
{
    [HttpGet("durum")]
    public YapayZekaDurumu Durum() => servis.Durum;
}
