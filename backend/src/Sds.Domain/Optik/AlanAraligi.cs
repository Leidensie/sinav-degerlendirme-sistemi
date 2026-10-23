namespace Sds.Domain.Optik;

/// <summary>Optik satırındaki bir alanın konumu: 0 tabanlı, bitiş dahil (örn. 0–8 = 9 karakter).</summary>
public record AlanAraligi(int Baslangic, int Bitis)
{
    public int Uzunluk => Bitis - Baslangic + 1;

    public bool Kesisir(AlanAraligi diger) => Baslangic <= diger.Bitis && diger.Baslangic <= Bitis;

    public override string ToString() => $"{Baslangic}–{Bitis}";
}
