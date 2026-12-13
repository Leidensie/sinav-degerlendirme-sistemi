using FluentAssertions;
using Sds.Application.YapayZeka;

namespace Sds.UnitTests.YapayZeka;

/// <summary>Modelin önerileri kullanıcıya gösterilmeden önce denetlenir: geçersiz numara, şık ve tekrar önerilmez (uydurma önlenir).</summary>
public class OneriTemizleyiciTestleri
{
    [Fact]
    public void Esleme_onerisi_gecersiz_kisimlari_atar()
    {
        SoruEslemeOnerisi[] oneriler =
        [
            new(1, 3, "cabd", "aynı soru"),
            new(2, 9, "ABCD", null),      // A'da 9. soru yok
            new(3, 1, "AAB", null),       // şık eşlemesi geçersiz
            new(3, 2, null, "tekrar"),    // aynı kitapçık sorusu ikinci kez
            new(7, 2, null, null),        // kitapçıkta 7. soru yok
            new(4, 3, null, null),        // A'nın 3. sorusu zaten 1'e verildi
        ];

        var sonuc = OneriTemizleyici.Esleme(oneriler, soruSayisi: 4);

        sonuc.Should().Equal(
            new SoruEslemeOnerisi(1, 3, "CABD", "aynı soru"),
            new SoruEslemeOnerisi(2, null, "ABCD", null),
            new SoruEslemeOnerisi(3, 1, null, null),
            new SoruEslemeOnerisi(4, null, null, null));
    }

    [Fact]
    public void Cikti_onerisi_gecersiz_numaralari_atar_ikincil_birincille_ayni_olamaz()
    {
        SoruCiktiOnerisi[] oneriler =
        [
            new(1, 1, 2, "türev"),
            new(2, 2, 2, null),
            new(3, 5, 1, null),
            new(9, 1, null, null),
            new(1, 2, null, "tekrar"),
            new(4, null, null, "Hiçbir çıktıyla ilgili değil."),
        ];

        var sonuc = OneriTemizleyici.Cikti(oneriler, soruSayisi: 4, ciktiSayisi: 2);

        // Çıktısız öneri gerekçesiyle kalır: öğretim elemanı o soruyu tabloda görür, isterse kendisi seçer (matrise eklenmez).
        sonuc.Should().Equal(
            new SoruCiktiOnerisi(1, 1, 2, "türev"),
            new SoruCiktiOnerisi(2, 2, null, null),
            new SoruCiktiOnerisi(3, 1, null, null),
            new SoruCiktiOnerisi(4, null, null, "Hiçbir çıktıyla ilgili değil."));
    }

    [Fact]
    public void Degerlendirme_metni_kirpilir_ve_bos_olamaz()
    {
        OneriTemizleyici.Metin("  Genel başarı iyi.\r\n\r\n\r\nÖneri: 3. soru.  ").Should().Be("Genel başarı iyi.\n\nÖneri: 3. soru.");
        var bos = () => OneriTemizleyici.Metin("   ");
        bos.Should().Throw<YapayZekaHatasi>();
        OneriTemizleyici.Metin(new string('a', 5000)).Length.Should().Be(4000);
    }
}
