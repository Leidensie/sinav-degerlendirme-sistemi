namespace Sds.Application.Ortak;

/// <summary>Dosya okunurken üretilen hata veya uyarı.</summary>
/// <param name="Satir">Dosyadaki 1 tabanlı satır numarası; dosyanın geneliyle ilgiliyse boş.</param>
public record DosyaMesaji(int? Satir, string Mesaj)
{
    public override string ToString() => Satir is null ? Mesaj : $"Satır {Satir}: {Mesaj}";
}
