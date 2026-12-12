using FluentAssertions;
using Sds.Application.Auth;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.UnitTests.Sahte;

namespace Sds.UnitTests.Auth;

public class SifreTalepServisiTestleri
{
    private readonly SahteAltyapi _a = new();
    private readonly Guid _yoneticiId = Guid.NewGuid();

    private TalepKapsami Bolum => TalepKapsami.Bolum(VarsayilanKurum.BolumId, _yoneticiId);

    private SifreTalepServisi Servis() => new(_a, _a, _a, _a, _a.Saat);

    private (Kullanici Kullanici, SifreSifirlamaTalebi Talep) SifresiDegismisKullaniciVeTalep()
    {
        var k = _a.KullaniciEkle();
        k.SifreyiDegistir("hash:unutulan1");
        var talep = new SifreSifirlamaTalebi(k.Id, _a.Saat.Simdi);
        _a.Talepler.Add(talep);
        return (k, talep);
    }

    [Fact]
    public async Task Onaylanan_talepte_sifre_rastgele_gecici_sifre_olur_ve_degistirme_zorunlu_olur()
    {
        var (k, talep) = SifresiDegismisKullaniciVeTalep();
        _a.Saat.Simdi = _a.Saat.Simdi.AddHours(2);

        var onay = await Servis().OnaylaAsync(Bolum, talep.Id);
        var dto = onay.Talep;

        onay.GeciciSifre.Should().Be("Gecici.Sifre01");
        k.SifreHash.Should().Be("hash:Gecici.Sifre01");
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

        var dto = await Servis().ReddetAsync(Bolum, talep.Id);

        dto.Durum.Should().Be(TalepDurumu.Reddedilen);
        k.SifreHash.Should().Be("hash:unutulan1");
        k.MustChangePassword.Should().BeFalse();
    }

    [Fact]
    public async Task Islenmis_talep_tekrar_onaylanamaz()
    {
        var (_, talep) = SifresiDegismisKullaniciVeTalep();
        await Servis().ReddetAsync(Bolum, talep.Id);

        var islem = () => Servis().OnaylaAsync(Bolum, talep.Id);

        await islem.Should().ThrowAsync<IsKuraliHatasi>();
    }

    [Fact]
    public async Task Olmayan_talep_bulunamadi_hatasi_verir()
    {
        var islem = () => Servis().OnaylaAsync(Bolum, Guid.NewGuid());

        await islem.Should().ThrowAsync<BulunamadiHatasi>();
    }

    [Fact]
    public async Task Talepler_duruma_gore_listelenir()
    {
        var (_, talep) = SifresiDegismisKullaniciVeTalep();
        var diger = _a.KullaniciEkle("veli@selcuk.edu.tr");
        _a.Talepler.Add(new SifreSifirlamaTalebi(diger.Id, _a.Saat.Simdi.AddMinutes(5)));
        await Servis().OnaylaAsync(Bolum, talep.Id);

        var bekleyen = await Servis().ListeleAsync(Bolum, TalepDurumu.Bekleyen);
        var onaylanan = await Servis().ListeleAsync(Bolum, TalepDurumu.Onaylanan);

        bekleyen.Should().ContainSingle().Which.Eposta.Should().Be("veli@selcuk.edu.tr");
        onaylanan.Should().ContainSingle().Which.Eposta.Should().Be("ali@selcuk.edu.tr");
    }
}

public class SifreTalebiKapsamiTestleri
{
    private readonly SahteAltyapi _a = new();

    private SifreTalepServisi Servis() => new(_a, _a, _a, _a, _a.Saat);

    private SifreSifirlamaTalebi Talep(Kullanici k)
    {
        var t = new SifreSifirlamaTalebi(k.Id, _a.Saat.Simdi);
        _a.Talepler.Add(t);
        return t;
    }

    [Fact]
    public async Task Ogretim_elemani_ve_yardimci_talebi_bolum_baskanina_baskaninki_dekanliga_duser()
    {
        var baskan = _a.KullaniciEkle("baskan@selcuk.edu.tr", rol: Rol.BolumBaskani | Rol.OgretimElemani);
        var dekan = _a.KullaniciEkle("dekan@selcuk.edu.tr", rol: Rol.Dekanlik);
        var hoca = Talep(_a.KullaniciEkle("hoca@selcuk.edu.tr"));
        var yardimci = Talep(_a.KullaniciEkle("yardimci@selcuk.edu.tr", rol: Rol.Yardimci));
        var baskaninTalebi = Talep(baskan);
        var baskaBolum = new Kullanici("Başka", "baska@selcuk.edu.tr", "9", null, Rol.OgretimElemani, "h", bolumId: Guid.NewGuid());
        _a.Kullanicilar.Add(baskaBolum);
        var baskaBolumTalebi = Talep(baskaBolum);

        var bolumKapsami = TalepKapsami.Bolum(VarsayilanKurum.BolumId, baskan.Id);
        var dekanlikKapsami = TalepKapsami.Dekanlik(dekan.Id);

        (await Servis().ListeleAsync(bolumKapsami, TalepDurumu.Bekleyen)).Select(t => t.Id).Should().BeEquivalentTo([hoca.Id, yardimci.Id]);
        (await Servis().ListeleAsync(dekanlikKapsami, TalepDurumu.Bekleyen)).Select(t => t.Id).Should().Equal(baskaninTalebi.Id);

        await FluentActions.Awaiting(() => Servis().OnaylaAsync(bolumKapsami, baskaninTalebi.Id)).Should().ThrowAsync<YetkisizHatasi>();
        await FluentActions.Awaiting(() => Servis().OnaylaAsync(bolumKapsami, baskaBolumTalebi.Id)).Should().ThrowAsync<YetkisizHatasi>();
        await FluentActions.Awaiting(() => Servis().ReddetAsync(dekanlikKapsami, hoca.Id)).Should().ThrowAsync<YetkisizHatasi>();
        baskaninTalebi.Durum.Should().Be(TalepDurumu.Bekleyen);
        (await Servis().OnaylaAsync(dekanlikKapsami, baskaninTalebi.Id)).GeciciSifre.Should().NotBeEmpty();
    }
}
