using FluentAssertions;
using Sds.Domain.IslemKayitlari;

namespace Sds.UnitTests.IslemKayitlari;

public class IslemKaydiTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Uzun_aciklama_ve_ayrinti_kisaltilir()
    {
        var k = new IslemKaydi(Zaman, Guid.NewGuid(), "Ali", "Öğretim Elemanı", IslemTuru.NotDegisikligi,
            new string('a', 600), ayrinti: new string('b', 9000));

        k.Aciklama.Should().HaveLength(IslemKaydi.AciklamaEnUzun).And.EndWith("…");
        k.Ayrinti.Should().HaveLength(IslemKaydi.AyrintiEnUzun);
    }

    [Fact]
    public void Aciklamasiz_kayit_olmaz()
    {
        var bos = () => new IslemKaydi(Zaman, null, "", "", IslemTuru.Giris, " ");
        bos.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Her_turun_turkce_adi_var()
    {
        Enum.GetValues<IslemTuru>().Should().OnlyContain(t => IslemKaydi.TurAdi(t) != t.ToString());
    }
}
