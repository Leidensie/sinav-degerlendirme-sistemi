using FluentAssertions;
using Npgsql;
using Sds.Infrastructure.Veritabani;

namespace Sds.UnitTests.Altyapi;

public class BaglantiDizesiTestleri
{
    [Fact]
    public void Anahtar_deger_bicimi_oldugu_gibi_kalir()
    {
        const string dize = "Host=localhost;Port=5432;Database=sds;Username=sds;Password=x";
        BaglantiDizesi.Normallestir(dize).Should().Be(dize);
    }

    [Fact]
    public void Neon_adresi_ssl_zorunlu_npgsql_bicimine_cevrilir()
    {
        var sonuc = BaglantiDizesi.Normallestir(
            "postgresql://sds_sahibi:p%40ss%3Aw0rd@ep-sessiz-gol-123456.eu-central-1.aws.neon.tech/sds?sslmode=require&channel_binding=require");

        var b = new NpgsqlConnectionStringBuilder(sonuc);
        b.Host.Should().Be("ep-sessiz-gol-123456.eu-central-1.aws.neon.tech");
        b.Port.Should().Be(5432);
        b.Database.Should().Be("sds");
        b.Username.Should().Be("sds_sahibi");
        b.Password.Should().Be("p@ss:w0rd");
        b.SslMode.Should().Be(SslMode.Require);
        b.ChannelBinding.Should().Be(ChannelBinding.Require);
    }

    [Fact]
    public void Port_ve_dogrulamali_ssl_kipi_okunur()
    {
        var b = new NpgsqlConnectionStringBuilder(
            BaglantiDizesi.Normallestir("postgres://u:s@db.ornek.local:6543/vt?sslmode=verify-full&connect_timeout=20"));

        b.Port.Should().Be(6543);
        b.SslMode.Should().Be(SslMode.VerifyFull);
        b.Timeout.Should().Be(20);
    }

    [Fact]
    public void Bilinmeyen_ssl_kipi_hata_verir()
    {
        var islem = () => BaglantiDizesi.Normallestir("postgresql://u:s@h/vt?sslmode=bazen");
        islem.Should().Throw<InvalidOperationException>().WithMessage("*sslmode*");
    }
}
