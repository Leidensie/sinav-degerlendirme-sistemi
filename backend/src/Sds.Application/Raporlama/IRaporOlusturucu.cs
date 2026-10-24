namespace Sds.Application.Raporlama;

public record RaporDosyasi(string DosyaAdi, string IcerikTuru, byte[] Icerik)
{
    public const string ExcelTuru = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}

/// <summary>
/// Dışarı verilen her dosya (Excel raporları, şablonlar) ayrı bir sınıfta üretilir; format değişince yalnızca o sınıf değişir.
/// Veri hazır gelir: oluşturucu hesap yapmaz, yalnızca yerleştirir.
/// </summary>
public interface IRaporOlusturucu<in TVeri>
{
    RaporDosyasi Olustur(TVeri veri);
}
