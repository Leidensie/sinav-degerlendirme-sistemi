namespace Sds.Domain.Kullanicilar;

public class SifreSifirlamaTalebi
{
    public Guid Id { get; private set; }
    public Guid KullaniciId { get; private set; }
    public Kullanici? Kullanici { get; private set; }
    public DateTimeOffset Tarih { get; private set; }
    public TalepDurumu Durum { get; private set; }
    public Guid? IsleyenId { get; private set; }
    public DateTimeOffset? IslemTarihi { get; private set; }

    private SifreSifirlamaTalebi()
    {
    }

    public SifreSifirlamaTalebi(Guid kullaniciId, DateTimeOffset tarih)
    {
        Id = Guid.NewGuid();
        KullaniciId = kullaniciId;
        Tarih = tarih;
        Durum = TalepDurumu.Bekleyen;
    }

    public void Onayla(Guid isleyenId, DateTimeOffset zaman) => Isle(TalepDurumu.Onaylanan, isleyenId, zaman);

    public void Reddet(Guid isleyenId, DateTimeOffset zaman) => Isle(TalepDurumu.Reddedilen, isleyenId, zaman);

    private void Isle(TalepDurumu yeniDurum, Guid isleyenId, DateTimeOffset zaman)
    {
        if (Durum != TalepDurumu.Bekleyen)
        {
            throw new IsKuraliHatasi("Bu talep daha önce işlenmiş.");
        }

        Durum = yeniDurum;
        IsleyenId = isleyenId;
        IslemTarihi = zaman;
    }
}
