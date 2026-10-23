namespace Sds.Domain.Dersler;

/// <summary>Dersin eğitmeni. Ders erişim yetkisi buna göre verilir (bkz. DersErisimHandler).</summary>
public class DersEgitmen
{
    public Guid DersId { get; private set; }
    public Guid KullaniciId { get; private set; }

    private DersEgitmen()
    {
    }

    public DersEgitmen(Guid dersId, Guid kullaniciId)
    {
        DersId = dersId;
        KullaniciId = kullaniciId;
    }
}
