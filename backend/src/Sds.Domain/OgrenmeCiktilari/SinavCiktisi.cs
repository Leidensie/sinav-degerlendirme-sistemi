namespace Sds.Domain.OgrenmeCiktilari;

/// <summary>
/// Bir sınavda kullanılan öğrenme çıktısı ve bağlı soruları (A kitapçığı numarasıyla). <see cref="Aciklama"/> çıktı metninin bu sınav
/// kaydedildiği andaki halidir (snapshot); katalogdaki metin sonradan düzeltilse de bu sınavın raporu değişmez.
/// </summary>
public class SinavCiktisi
{
    public Guid Id { get; private set; }
    public Guid SinavId { get; private set; }

    /// <summary>Katalogdaki çıktının kalıcı kimliği (<see cref="OgrenmeCiktisi"/>); dönem birleştirmesi buna göre yapılır.</summary>
    public Guid OgrenmeCiktisiId { get; private set; }

    /// <summary>1'den başlar; raporda "ÖÇ{Sira}" olarak gösterilir.</summary>
    public int Sira { get; private set; }

    public string Aciklama { get; private set; } = string.Empty;

    /// <summary>Bağlı sorular, A kitapçığına göre, artan sırada.</summary>
    public IReadOnlyList<int> Sorular { get; private set; } = [];

    private SinavCiktisi()
    {
    }

    internal SinavCiktisi(Guid sinavId, Guid ogrenmeCiktisiId)
    {
        Id = Guid.NewGuid();
        SinavId = sinavId;
        OgrenmeCiktisiId = ogrenmeCiktisiId;
    }

    public string Kod => $"ÖÇ{Sira}";

    internal void Guncelle(int sira, string aciklama, IReadOnlyList<int> sorular)
    {
        Sira = sira;
        Aciklama = aciklama;
        Sorular = sorular;
    }

    internal void SorulariTemizle() => Sorular = [];
}

/// <summary>Birden fazla kitapçıklı sınavda bir kitapçığın (B, C, D) A kitapçığına eşlemesi.</summary>
public class KitapcikSoruEslemesi
{
    public Guid SinavId { get; private set; }
    public string Kitapcik { get; private set; } = string.Empty;

    /// <summary><c>ASorulari[j - 1]</c>: kitapçığın j. sorusunun A kitapçığındaki numarası.</summary>
    public IReadOnlyList<int> ASorulari { get; private set; } = [];

    /// <summary>Soru sırasıyla şık eşlemeleri (<see cref="SikEslemeKurali"/>); hiç girilmediyse boş, soru bazında boş eleman "aynı sıra".</summary>
    public IReadOnlyList<string?>? SikEslemeleri { get; private set; }

    private KitapcikSoruEslemesi()
    {
    }

    internal KitapcikSoruEslemesi(Guid sinavId, string kitapcik, IReadOnlyList<int> aSorulari, IReadOnlyList<string?>? sikEslemeleri)
    {
        SinavId = sinavId;
        Kitapcik = kitapcik;
        ASorulari = aSorulari;
        SikEslemeleri = sikEslemeleri;
    }

    internal void Guncelle(IReadOnlyList<int> aSorulari, IReadOnlyList<string?>? sikEslemeleri)
    {
        ASorulari = aSorulari;
        SikEslemeleri = sikEslemeleri;
    }
}

/// <summary>Kaydedilecek çıktı; sıra listedeki sırasıdır.</summary>
public record SinavCiktisiGirdisi(Guid OgrenmeCiktisiId, string Aciklama, IReadOnlyList<int> Sorular);
