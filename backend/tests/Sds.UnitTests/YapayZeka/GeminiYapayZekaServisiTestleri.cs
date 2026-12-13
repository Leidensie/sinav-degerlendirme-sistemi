using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Sds.Application.YapayZeka;
using Sds.Domain.Sinavlar;
using Sds.Infrastructure.YapayZeka;

namespace Sds.UnitTests.YapayZeka;

/// <summary>
/// Gemini uygulaması gerçek API'ye gitmeden, kaydedilmiş örnek yanıtlarla (Ornekler/*.json) sınanır: istek biçimi, anahtarın yalnız
/// başlıkta gitmesi, yanıtın çözülmesi ve hata durumlarının anlaşılır mesaja dönmesi.
/// </summary>
public class GeminiYapayZekaServisiTestleri
{
    private const string Anahtar = "test-anahtari-gizli";

    /// <summary>Hazır yanıt döner; <see cref="OncekiDurumlar"/> doluysa önce sırayla onları (yeniden denemeyi sınamak için).</summary>
    private sealed class SahteHttp(HttpStatusCode durum, string govde) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Istek, string Govde)> Istekler { get; } = [];

        public Queue<HttpStatusCode> OncekiDurumlar { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Istekler.Add((request, request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)));
            var d = OncekiDurumlar.TryDequeue(out var once) ? once : durum;
            return new HttpResponseMessage(d) { Content = new StringContent(govde, Encoding.UTF8, "application/json") };
        }
    }

    private static string Ornek(string ad) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "YapayZeka", "Ornekler", ad));

    private static (GeminiYapayZekaServisi Servis, SahteHttp Http) Kur(string ornek, HttpStatusCode durum = HttpStatusCode.OK, string? model = null)
    {
        var http = new SahteHttp(durum, ornek.EndsWith(".json") ? Ornek(ornek) : ornek);
        var ayar = new YapayZekaAyarlari { ApiKey = Anahtar, Model = model, YenidenDenemeBekleme = TimeSpan.Zero };
        return (new GeminiYapayZekaServisi(new HttpClient(http), ayar, NullLogger<GeminiYapayZekaServisi>.Instance), http);
    }

    private static readonly SoruMetni[] Sorular =
    [
        new(1, "Bağlı listenin başına eklemenin karmaşıklığı?", new Dictionary<string, string> { ["A"] = "O(1)", ["B"] = "O(n)" }, "A", 5, false),
        new(2, "Yığın hangi ilkeyle çalışır?", new Dictionary<string, string> { ["A"] = "FIFO", ["B"] = "LIFO" }, "B", 5, false),
    ];

    [Fact]
    public async Task Kitapcik_pdf_satir_ici_gider_yanit_soru_metnine_cevrilir()
    {
        var (servis, http) = Kur("kitapcik.json");

        var sonuc = await servis.KitapcikAyristirAsync(new KitapcikBelgesi("vize-a.pdf", "application/pdf", [1, 2, 3]));

        sonuc.Sorular.Should().HaveCount(3);
        sonuc.Sorular[0].DogruCevap.Should().Be("A");
        sonuc.Sorular[0].Secenekler["D"].Should().Be("O(n²)");
        sonuc.Sorular[1].DogruCevap.Should().BeNull("kitapçıkta işaretli olmayan cevap uydurulmaz");
        sonuc.Sorular[2].Okunamadi.Should().BeTrue();
        sonuc.Uyarilar.Should().ContainSingle();

        var (istek, govde) = http.Istekler.Single();
        istek.RequestUri!.ToString().Should().Be("https://generativelanguage.googleapis.com/v1beta/models/gemini-flash-latest:generateContent");
        istek.Headers.GetValues("x-goog-api-key").Should().Equal(Anahtar);
        istek.RequestUri.Query.Should().NotContain(Anahtar);
        var json = JsonNode.Parse(govde)!;
        json["generationConfig"]!["responseMimeType"]!.GetValue<string>().Should().Be("application/json");
        json["generationConfig"]!["responseSchema"]!["properties"]!["sorular"].Should().NotBeNull();
        json["contents"]![0]!["parts"]![1]!["inline_data"]!["mime_type"]!.GetValue<string>().Should().Be("application/pdf");
        json["contents"]![0]!["parts"]![1]!["inline_data"]!["data"]!.GetValue<string>().Should().Be(Convert.ToBase64String([1, 2, 3]));
    }

    [Fact]
    public async Task Docx_metne_cevrilip_gonderilir()
    {
        var (servis, http) = Kur("kitapcik.json");

        await servis.KitapcikAyristirAsync(new KitapcikBelgesi(
            "vize.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", Docx("1) Yığın hangi ilkeyle çalışır?", "A) FIFO")));

        var json = JsonNode.Parse(http.Istekler.Single().Govde)!;
        json["contents"]![0]!["parts"]![1]!["text"]!.GetValue<string>().Should().Contain("1) Yığın hangi ilkeyle çalışır?\nA) FIFO");
    }

    [Fact]
    public async Task Esleme_ve_cikti_onerisi_cozulur_model_ayardan_gelir()
    {
        var (servis, http) = Kur("esleme.json", model: "gemini-test-model");

        var esleme = await servis.KitapcikEslemeOnerAsync(Sorular, "B", Sorular);

        esleme.Should().HaveCount(3);
        esleme[0].Should().Be(new SoruEslemeOnerisi(1, 2, "BADC", "Yığın sorusu"));
        http.Istekler.Single().Istek.RequestUri!.AbsolutePath.Should().EndWith("/models/gemini-test-model:generateContent");
        servis.Durum.Model.Should().Be("gemini-test-model");
        http.Istekler.Single().Govde.Should().Contain("B KİTAPÇIĞI").And.Contain("Yığın hangi ilkeyle");

        var (servis2, _) = Kur("cikti.json");
        var cikti = await servis2.SoruCiktiOnerAsync(Sorular, [new CiktiMetni(1, "Algoritma analizi yapar"), new CiktiMetni(2, "Veri yapısı seçer")]);
        cikti.Should().Equal(new SoruCiktiOnerisi(1, 1, null, "Karmaşıklık analizi"), new SoruCiktiOnerisi(2, 2, 1, "Veri yapısı seçimi"));
    }

    [Fact]
    public async Task Degerlendirme_istegi_ogrenci_bilgisi_icermez()
    {
        var (servis, http) = Kur("degerlendirme.json");
        var veri = new DegerlendirmeVerisi(
            "BIL301", "Veri Yapıları", "Vize", "Çoktan seçmeli", 108, 59.9m, 51.9m, 60,
            [new DegerlendirmeSorusu(3, 4, 22, "B", 41.5m, "Ağacın yüksekliği")],
            [new DegerlendirmeCiktisi("ÖÇ1", "Algoritma analizi", 48, 40, [1, 3])]);

        var metin = await servis.DegerlendirmeUretAsync(veri);

        metin.Should().StartWith("Sınava 108 öğrenci girmiş");
        var govde = JsonNode.Parse(http.Istekler.Single().Govde)!["contents"]![0]!["parts"]![0]!["text"]!.GetValue<string>();
        govde.Should().Contain("\"giren\":108").And.Contain("Ağacın yüksekliği");
        govde.Should().NotContainAny("ogrenciNo", "adSoyad");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "*anahtarı geçersiz*")]
    [InlineData(HttpStatusCode.NotFound, "*modeli bulunamadı*")]
    [InlineData((HttpStatusCode)429, "*kota*")]
    [InlineData(HttpStatusCode.InternalServerError, "*yanıt vermiyor*")]
    public async Task Hata_kodlari_anlasilir_mesaja_doner_anahtar_mesajda_yok(HttpStatusCode durum, string mesaj)
    {
        var (servis, _) = Kur("{\"error\":{\"code\":" + (int)durum + ",\"message\":\"API key " + Anahtar + " not valid\"}}", durum);

        var cagri = () => servis.DegerlendirmeUretAsync(new DegerlendirmeVerisi("B", "A", "Vize", "x", 1, 1, 1, 60, [], []));

        (await cagri.Should().ThrowAsync<YapayZekaHatasi>().WithMessage(mesaj)).Which.Message.Should().NotContain(Anahtar);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Gecici_sunucu_hatasinda_bir_kez_yeniden_denenir(HttpStatusCode gecici)
    {
        // Gerçek denemede Gemini yoğunken 503 döndü; ikinci istek başarılıydı.
        var (servis, http) = Kur("{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"{\\\"metin\\\":\\\"Taslak\\\"}\"}]}}]}");
        http.OncekiDurumlar.Enqueue(gecici);

        var metin = await servis.DegerlendirmeUretAsync(new DegerlendirmeVerisi("B", "A", "Vize", "x", 1, 1, 1, 60, [], []));

        metin.Should().Be("Taslak");
        http.Istekler.Should().HaveCount(2);
        http.Istekler[1].Govde.Should().Be(http.Istekler[0].Govde);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, 2)]
    [InlineData((HttpStatusCode)429, 1)]
    [InlineData(HttpStatusCode.BadRequest, 1)]
    public async Task Kalici_hata_en_fazla_bir_kez_yeniden_denenir(HttpStatusCode durum, int istekSayisi)
    {
        var (servis, http) = Kur("{}", durum);

        var cagri = () => servis.DegerlendirmeUretAsync(new DegerlendirmeVerisi("B", "A", "Vize", "x", 1, 1, 1, 60, [], []));

        await cagri.Should().ThrowAsync<YapayZekaHatasi>();
        http.Istekler.Should().HaveCount(istekSayisi);
    }

    [Theory]
    [InlineData("yarida.json", "*yarıda kesildi*")]
    [InlineData("engellendi.json", "*güvenlik filtresine*")]
    [InlineData("{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"bu json degil\"}]}}]}", "*okunamadı*")]
    public async Task Bozuk_ya_da_yarim_yanit_hata_olur(string ornek, string mesaj)
    {
        var (servis, _) = Kur(ornek);

        var cagri = () => servis.SoruCiktiOnerAsync(Sorular, [new CiktiMetni(1, "x")]);

        await cagri.Should().ThrowAsync<YapayZekaHatasi>().WithMessage(mesaj);
    }

    [Fact]
    public async Task Ulasilamazsa_hata_mesaji()
    {
        var servis = new GeminiYapayZekaServisi(new HttpClient(new KopukHttp()), new YapayZekaAyarlari { ApiKey = Anahtar }, NullLogger<GeminiYapayZekaServisi>.Instance);

        var cagri = () => servis.SoruCiktiOnerAsync(Sorular, [new CiktiMetni(1, "x")]);

        await cagri.Should().ThrowAsync<YapayZekaHatasi>().WithMessage("*ulaşılamıyor*");
    }

    private sealed class KopukHttp : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("bağlantı yok");
    }

    private static byte[] Docx(params string[] paragraflar)
    {
        using var akis = new MemoryStream();
        using (var belge = WordprocessingDocument.Create(akis, WordprocessingDocumentType.Document))
        {
            var ana = belge.AddMainDocumentPart();
            ana.Document = new Document(new Body(paragraflar.Select(p => new Paragraph(new Run(new Text(p))))));
        }

        return akis.ToArray();
    }
}
