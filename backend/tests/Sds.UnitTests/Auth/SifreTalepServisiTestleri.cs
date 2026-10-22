using FluentAssertions;
using Sds.Application.Auth;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Kullanicilar;
using Sds.UnitTests.Sahte;

namespace Sds.UnitTests.Auth;

public class SifreTalepServisiTestleri
{
    private readonly SahteAltyapi _a = new();
    private readonly Guid _yoneticiId = Guid.NewGuid();

    private SifreTalepServisi Servis() => new(_a, _a, _a, _a.Saat);

    private (Kullanici Kullanici, SifreSifirlamaTalebi Talep) SifresiDegismisKullaniciVeTalep()
    {
        var k = _a.KullaniciEkle();
        k.SifreyiDegistir("hash:unutulan1");
        var talep = new SifreSifirlamaTalebi(k.Id, _a.Saat.Simdi);
        _a.Talepler.Add(talep);
        return (k, talep);
    }

    [Fact]
    public async Task Onaylanan_talepte_sifre_kurala_doner_ve_degistirme_zorunlu_olur()
    {
        var (k, talep) = SifresiDegismisKullaniciVeTalep();
        _a.Saat.Simdi = _a.Saat.Simdi.AddHours(2);

        var dto = await Servis().OnaylaAsync(talep.Id, _yoneticiId);

        k.SifreHash.Should().Be("hash:ali12345*");
        k.MustChangePassword.Should().BeTrue();
        dto.Durum.Should().Be(TalepDurumu.Onaylanan);
        dto.IslemTarihi.Should().Be(_a.Saat.Simdi);
        talep.IsleyenId.Should().Be(_yoneticiId);
        _a.KaydetSayisi.Should().Be(1);
    }

    [Fact]
    public async Task Reddedilen_talepte_sifre_degismez()
    {
        var (k, talep) = SifresiDegismisKullaniciVeTalep();

        var dto = await Servis().ReddetAsync(talep.Id, _yoneticiId);

        dto.Durum.Should().Be(TalepDurumu.Reddedilen);
        k.SifreHash.Should().Be("hash:unutulan1");
        k.MustChangePassword.Should().BeFalse();
    }

    [Fact]
    public async Task Islenmis_talep_tekrar_onaylanamaz()
    {
        var (_, talep) = SifresiDegismisKullaniciVeTalep();
        await Servis().ReddetAsync(talep.Id, _yoneticiId);

        var islem = () => Servis().OnaylaAsync(talep.Id, _yoneticiId);

        await islem.Should().ThrowAsync<IsKuraliHatasi>();
    }

    [Fact]
    public async Task Olmayan_talep_bulunamadi_hatasi_verir()
    {
        var islem = () => Servis().OnaylaAsync(Guid.NewGuid(), _yoneticiId);

        await islem.Should().ThrowAsync<BulunamadiHatasi>();
    }

    [Fact]
    public async Task Talepler_duruma_gore_listelenir()
    {
        var (_, talep) = SifresiDegismisKullaniciVeTalep();
        var diger = _a.KullaniciEkle("veli@selcuk.edu.tr");
        _a.Talepler.Add(new SifreSifirlamaTalebi(diger.Id, _a.Saat.Simdi.AddMinutes(5)));
        await Servis().OnaylaAsync(talep.Id, _yoneticiId);

        var bekleyen = await Servis().ListeleAsync(TalepDurumu.Bekleyen);
        var onaylanan = await Servis().ListeleAsync(TalepDurumu.Onaylanan);

        bekleyen.Should().ContainSingle().Which.Eposta.Should().Be("veli@selcuk.edu.tr");
        onaylanan.Should().ContainSingle().Which.Eposta.Should().Be("ali@selcuk.edu.tr");
    }
}
