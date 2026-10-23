using Sds.Application.Ortak;

namespace Sds.Application.SinifListesi;

/// <summary>
/// Excel listelerinde öğrenci no ve ad sütunlarını tanıyan başlık adları (<see cref="BaslikMetni"/> ile normalleştirilmiş,
/// tam eşleşme). Listeler öncelik sırasındadır: OBİS listelerinde "No" çoğu zaman sıra numarası olduğu için
/// "Öğrenci No"/"Numara" önce aranır.
/// [AÇIK] Gerçek OBİS dosyası gelince bu adlar güncellenecek (GEREKSINIMLER §7.1).
/// </summary>
/// <param name="AranacakSatirSayisi">Başlık satırı ilk bu kadar satırda aranır.</param>
public record BaslikEslemeAyari(
    IReadOnlyList<string> OgrenciNo,
    IReadOnlyList<string> AdSoyad,
    IReadOnlyList<string> Ad,
    IReadOnlyList<string> Soyad,
    int AranacakSatirSayisi)
{
    public static readonly BaslikEslemeAyari Varsayilan = new(
        OgrenciNo: ["OGRENCINO", "OGRENCINUMARASI", "OGRNO", "OGRENCINUMARA", "NUMARA", "NUMARASI", "NO"],
        AdSoyad: ["ADSOYAD", "ADISOYADI", "ADSOYADI", "ADIVESOYADI", "ADVESOYAD", "OGRENCIADISOYADI", "OGRENCIADSOYAD", "ISIMSOYISIM"],
        Ad: ["ADI", "AD", "ISIM", "OGRENCIADI"],
        Soyad: ["SOYADI", "SOYAD", "SOYISIM", "OGRENCISOYADI"],
        AranacakSatirSayisi: 15);
}
