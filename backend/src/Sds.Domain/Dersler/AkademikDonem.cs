namespace Sds.Domain.Dersler;

/// <summary>Bir akademik yılın Güz ya da Bahar dönemi. (Yil, Donem) tekildir; ilk ders eklenirken oluşturulur.</summary>
public class AkademikDonem
{
    public Guid Id { get; private set; }

    /// <summary>"2026-2027" biçiminde.</summary>
    public string Yil { get; private set; } = string.Empty;

    public Donem Donem { get; private set; }

    private AkademikDonem()
    {
    }

    public AkademikDonem(AkademikYil yil, Donem donem)
    {
        Id = Guid.NewGuid();
        Yil = yil.ToString();
        Donem = donem;
    }

    public AkademikYil AkademikYil => AkademikYil.Ayristir(Yil);
}
