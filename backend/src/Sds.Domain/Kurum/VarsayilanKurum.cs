namespace Sds.Domain.Kurum;

/// <summary>
/// Migration'ın eklediği başlangıç fakülte ve bölümü (GEREKSINIMLER-v2 §10: temiz kurulumda Bilgisayar Mühendisliği). Adları Dekanlık
/// değiştirebilir; kimlikler sabittir (v2 öncesi dersler ve öğretim üyeleri bu bölüme taşındı).
/// </summary>
public static class VarsayilanKurum
{
    public static readonly Guid FakulteId = new("5d5a0f0e-1a2b-4c3d-8e9f-000000000001");
    public static readonly Guid BolumId = new("5d5a0f0e-1a2b-4c3d-8e9f-000000000101");

    public const string FakulteAdi = "Teknoloji Fakültesi";
    public const string BolumAdi = "Bilgisayar Mühendisliği";
}
