namespace Sds.Domain.Dersler;

/// <summary>
/// Dersin yardımcı öğretim elemanı (GEREKSINIMLER-v2 §1). Ders bir akademik döneme ait olduğundan atama da o ders + dönem içindir.
/// Yardımcı derste eğitmenle aynı sınav işlemlerini yapar; yardımcı atayamaz ve rapor gönderemez.
/// </summary>
public class DersYardimci
{
    public Guid DersId { get; private set; }
    public Guid KullaniciId { get; private set; }
    public Guid AtayanId { get; private set; }
    public DateTimeOffset Tarih { get; private set; }

    private DersYardimci()
    {
    }

    public DersYardimci(Guid dersId, Guid kullaniciId, Guid atayanId, DateTimeOffset tarih)
    {
        DersId = dersId;
        KullaniciId = kullaniciId;
        AtayanId = atayanId;
        Tarih = tarih;
    }
}
