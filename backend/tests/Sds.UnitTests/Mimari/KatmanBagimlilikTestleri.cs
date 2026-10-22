using FluentAssertions;
using Sds.Domain;

namespace Sds.UnitTests.Mimari;

public class KatmanBagimlilikTestleri
{
    [Fact]
    public void Domain_baska_katmana_ve_dis_kutuphaneye_bagimli_olmamali()
    {
        var referanslar = typeof(DomainKatmani).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name!)
            .ToList();

        referanslar.Should().NotContain(a => a.StartsWith("Sds."));
        referanslar.Should().NotContain(a => a.StartsWith("Microsoft.EntityFrameworkCore"));
        referanslar.Should().NotContain(a => a.StartsWith("ClosedXML"));
    }

    [Fact]
    public void Application_altyapiya_ve_apiye_bagimli_olmamali()
    {
        var referanslar = typeof(Sds.Application.DependencyInjection).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name!)
            .ToList();

        referanslar.Should().NotContain(["Sds.Infrastructure", "Sds.Api"]);
        referanslar.Should().NotContain(a => a.StartsWith("Microsoft.EntityFrameworkCore"));
    }
}
