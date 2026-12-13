using System.Text.Json.Nodes;

namespace Sds.Infrastructure.YapayZeka;

/// <summary>Gemini'ye giden yönergeler (Türkçe). Model uydurmamalı: emin olmadığı yeri boş bırakır ya da "okunamadı" der.</summary>
internal static class Istemler
{
    public const string KitapcikAyristirma = """
        Sen bir üniversite sınav kitapçığını okuyan yardımcısın. Ekteki belge çoktan seçmeli bir sınavın soru kitapçığıdır.
        Her soru için şunları çıkar: soru numarası (soruNo), soru metni (metin), şıklar (secenekler: harf A–E ve metni),
        kitapçıkta açıkça işaretliyse doğru cevap (dogruCevap, örn. "C"; birden fazla doğru varsa "CD"), kitapçıkta yazılıysa puanı (puan).
        Kurallar:
        - Hiçbir şeyi uydurma. Kitapçıkta doğru cevap ya da puan yazmıyorsa bu alanları null bırak.
        - Okunamayan, eksik ya da şekil/tablo yüzünden anlaşılamayan soruyu okunamadi = true olarak işaretle; okuyabildiğin kadarını yaz.
        - Soru metnini kısaltma, düzeltme ya da çevirme; şekil varsa metne "[şekil]" yaz.
        - Belirsiz gördüğün her durumu kısa bir Türkçe cümleyle uyarilar listesine ekle. Sorunsuz okuduğun şeyleri (sayfaya taşan şıklar,
          cevabı nereden okuduğun gibi) uyarı olarak yazma; uyarı yalnız öğretim elemanının denetlemesi gereken yerler içindir.
        - Kapak, açıklama ve öğrenci bilgisi alanlarını soru sayma.
        """;

    public const string KitapcikEsleme = """
        Aynı sınavın A ve {K} kitapçıkları aşağıdadır. Kitapçıklarda soruların sırası VE şıkların sırası değişmiş olabilir.
        {K} kitapçığındaki her soru için:
        - kitapcikSoruNo: {K} kitapçığındaki soru numarası,
        - aSoruNo: A kitapçığında aynı sorunun numarası (bulamazsan null),
        - sikEslemesi: {K} kitapçığındaki şıkların sırasıyla A kitapçığındaki karşılıklarının harfleri. Örnek: "CABD" demek {K}'deki A şıkkı
          A kitapçığındaki C şıkkıdır, B şıkkı A'dakidir, C şıkkı B'dekidir, D şıkkı D'dekidir. Şıklar aynı sıradaysa "ABCD" (ya da "ABCDE") yaz;
          emin değilsen null.
        - gerekce: çok kısa açıklama.
        Eşleştirmeyi metin içeriğine göre yap; numaraya ya da sıraya göre tahmin etme. Her A sorusu en fazla bir kez kullanılabilir.
        """;

    public const string CiktiOnerisi = """
        Bir üniversite dersinin öğrenme çıktıları ve bir sınavın soruları aşağıdadır. Her soru için en uygun öğrenme çıktısını öner:
        - soruNo: soru numarası,
        - birincil: sorunun en çok ölçtüğü çıktının numarası,
        - ikincil: varsa ikinci derecede ilişkili çıktının numarası (yoksa null),
        - gerekce: Türkçe, en fazla bir cümle.
        Listedeki her soru için bir öğe yaz. Yalnız listedeki çıktı numaralarını kullan. Hiçbir çıktıyla ilişkisi yoksa birincil = null bırak
        ve nedenini gerekce'ye yaz.
        """;

    public const string Degerlendirme = """
        Bir üniversite sınavının analiz sonuçları aşağıdadır (yalnız toplu sayılar; öğrenci bilgisi yok). Öğretim elemanı adına
        "Sınavın Değerlendirmesi" metni yaz (Türkçe, resmi ama sade, en fazla 250 kelime, düz metin, madde işareti olarak "- " kullanabilirsin):
        1. Genel başarı: giren sayısı, ortalama, başarı oranı (geçme puanına göre).
        2. Başarısı düşük ve yüksek sorular ile öğrenme çıktıları; çok seçilen yanlış şıklar (varsa) ve olası nedeni.
        3. İyileştirme önerileri: her öneriyi ilgili soru ya da çıktı numarası ve oranla gerekçelendir (örn. "3. soru, %22 doğru").
        Verilmeyen bilgiyi uydurma; sayıları olduğu gibi kullan. Sonucu "metin" alanına yaz.
        """;
}

/// <summary>Gemini <c>responseSchema</c> tanımları (OpenAPI alt kümesi).</summary>
internal static class Semalar
{
    public static JsonObject Ayristirma => Nesne(
        ("sorular", Dizi(Nesne(
            ("soruNo", Tur("INTEGER")),
            ("metin", Tur("STRING")),
            ("secenekler", Dizi(Nesne(("harf", Tur("STRING")), ("metin", Tur("STRING"))))),
            ("dogruCevap", Bos(Tur("STRING"))),
            ("puan", Bos(Tur("NUMBER"))),
            ("okunamadi", Tur("BOOLEAN"))))),
        ("uyarilar", Dizi(Tur("STRING"))));

    public static JsonObject Esleme => Nesne(
        ("eslemeler", Dizi(Nesne(
            ("kitapcikSoruNo", Tur("INTEGER")),
            ("aSoruNo", Bos(Tur("INTEGER"))),
            ("sikEslemesi", Bos(Tur("STRING"))),
            ("gerekce", Tur("STRING"))))));

    public static JsonObject Cikti => Nesne(
        ("oneriler", Dizi(Nesne(
            ("soruNo", Tur("INTEGER")),
            ("birincil", Bos(Tur("INTEGER"))),
            ("ikincil", Bos(Tur("INTEGER"))),
            ("gerekce", Tur("STRING"))))));

    public static JsonObject Degerlendirme => Nesne(("metin", Tur("STRING")));

    private static JsonObject Tur(string tur) => new() { ["type"] = tur };

    private static JsonObject Bos(JsonObject sema)
    {
        sema["nullable"] = true;
        return sema;
    }

    private static JsonObject Dizi(JsonObject oge) => new() { ["type"] = "ARRAY", ["items"] = oge };

    /// <summary>Boş olamayan alanlar zorunludur.</summary>
    private static JsonObject Nesne(params (string Ad, JsonObject Sema)[] alanlar)
    {
        var ozellikler = new JsonObject();
        var zorunlu = new JsonArray();
        foreach (var (ad, sema) in alanlar)
        {
            ozellikler[ad] = sema;
            if (sema["nullable"] is null)
            {
                zorunlu.Add(ad);
            }
        }

        return new JsonObject { ["type"] = "OBJECT", ["properties"] = ozellikler, ["required"] = zorunlu };
    }
}
