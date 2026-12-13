using FluentAssertions;
using Sds.Application.YapayZeka;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.YapayZeka;

/// <summary>
/// Kitapçık eşlemesinin metinden kesin kısmı: soru kökü ve şıklar birebir aynıysa yapay zekaya gerek yoktur.
/// Gerçek Gemini denemesinde 25 sorunun 3'ünde iki şıkkın yeri karıştırılmıştı; metin eşlemesi bunu önler.
/// </summary>
public class MetinEslestiriciTestleri
{
    private static SoruMetni Soru(int no, string metin, params string[] siklar) =>
        new(no, metin, siklar.Select((s, i) => (Harf: ((char)('A' + i)).ToString(), s)).ToDictionary(x => x.Harf, x => x.s), null, null, false);

    [Fact]
    public void Soru_ve_siklar_metinden_eslenir_sira_ayniysa_sik_eslemesi_bos()
    {
        SoruMetni[] a =
        [
            Soru(1, "Yığın hangi ilkeyle çalışır?", "LIFO", "FIFO", "Rastgele", "Öncelik"),
            Soru(2, "f(n) = 3n² + 5n + 7 için büyük O nedir?", "O(n)", "O(n²)", "O(n³)", "O(1)"),
        ];
        SoruMetni[] b =
        [
            // Boşluk ve büyük/küçük harf farkı önemsenmez.
            Soru(1, "f(n) = 3n²  + 5n + 7 için BÜYÜK O nedir? ", "O(n³)", "O(n²)", "O(1)", "O(n)"),
            Soru(2, "Yığın hangi ilkeyle çalışır?", "LIFO", "FIFO", "Rastgele", "Öncelik"),
        ];

        var sonuc = MetinEslestirici.Esle(a, b);

        sonuc.Should().Equal(
            new MetinEslemesi(1, 2, "CBDA", SikKesin: true),
            new MetinEslemesi(2, 1, null, SikKesin: true));
        sonuc.Should().OnlyContain(e => e.Tam);
    }

    [Fact]
    public void Belirsiz_ya_da_farkli_metinde_kesin_sonuc_verilmez()
    {
        SoruMetni[] a =
        [
            Soru(1, "Aynı kök", "1", "2", "3"),
            Soru(2, "Aynı kök", "1", "2", "3"),
            Soru(3, "Kuyruk hangi ilkeyle çalışır?", "FIFO", "LIFO", "Rastgele"),
            Soru(4, "Dizide erişim karmaşıklığı?", "O(1)", "O(n)", "O(n)"),
        ];
        SoruMetni[] b =
        [
            Soru(1, "Aynı kök", "1", "2", "3"),                                   // A'da iki aday: soru kesin değil
            Soru(2, "Kuyruk hangi ilkeyle çalışır?", "LIFO", "FIFO", "Sırasız"),   // soru kesin, bir şık farklı: şık kesin değil
            Soru(3, "Dizide erişim karmaşıklığı?", "O(n)", "O(1)", "O(n)"),        // A'da yinelenen şık: şık kesin değil
            Soru(4, "Bambaşka bir soru"),
        ];

        var sonuc = MetinEslestirici.Esle(a, b);

        sonuc.Should().Equal(
            new MetinEslemesi(1, null, null, SikKesin: false),
            new MetinEslemesi(2, 3, null, SikKesin: false),
            new MetinEslemesi(3, 4, null, SikKesin: false),
            new MetinEslemesi(4, null, null, SikKesin: false));
        sonuc.Should().NotContain(e => e.Tam);
    }

    [Fact]
    public void Okunamayan_soru_metinden_eslenmez_ayni_koke_iki_kitapcik_sorusu_varsa_kesin_degil()
    {
        SoruMetni[] a = [Soru(1, "Kök", "x", "y"), Soru(2, "Diğer", "x", "y")];
        SoruMetni[] b =
        [
            Soru(1, "Kök", "y", "x"),
            Soru(2, "Kök", "x", "y"),
            Soru(3, "Diğer", "y", "x") with { Okunamadi = true },
        ];

        var sonuc = MetinEslestirici.Esle(a, b);

        sonuc.Should().Equal(
            new MetinEslemesi(1, null, null, SikKesin: false),
            new MetinEslemesi(2, null, null, SikKesin: false),
            new MetinEslemesi(3, null, null, SikKesin: false));
    }

    [Fact]
    public void Kesin_sonuclar_yapay_zeka_onerisinin_ustune_yazilir_gerisi_onerden_gelir()
    {
        MetinEslemesi[] kesin =
        [
            new(1, 2, "CBDA", SikKesin: true),
            new(2, 1, null, SikKesin: false),
            new(3, null, null, SikKesin: false),
        ];
        SoruEslemeOnerisi[] oneri =
        [
            new(1, 2, "CBAD", "şıklar karışık"),
            new(2, 3, "BADC", "benzer kök"),
            new(3, 3, "ABDC", "anlamca aynı"),
        ];

        var sonuc = MetinEslestirici.Birlestir(kesin, oneri);

        sonuc.Should().Equal(
            new SoruEslemeOnerisi(1, 2, "CBDA", MetinEslestirici.KesinGerekce),
            // Soru metinden kesin; öneri başka A sorusunu gösterdiği için şık eşlemesi kullanılmaz.
            new SoruEslemeOnerisi(2, 1, null, MetinEslestirici.SoruKesinGerekce),
            new SoruEslemeOnerisi(3, 3, "ABDC", "anlamca aynı"));
    }
}
