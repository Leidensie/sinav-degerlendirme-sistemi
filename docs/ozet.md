# SDS – Çalışma özeti (v2: Aşama 12a, 12b ve 14 tamamlandı)

Önceki özetler: `git show 58f3877:docs/ozet.md` (v1 sonu), `git show 71b84f6:docs/ozet.md` (12a yarım kaldığı an).
Gereksinimler: `docs/GEREKSINIMLER-v2.md` (çelişkide v2 geçerli). Ayrıntılı ilerleme: `docs/ILERLEME.md`.

## Durum

| Aşama | Branch | PR | Durum |
|---|---|---|---|
| 12a – Roller, bölüm, yardımcı, dönem durumu, güvenli şifreler | `asama-12a-roller` | #15 | main'de |
| 12b – İşlem kayıtları, rapor gönderme, GANO'nun kaldırılması, İOK kağıtlar | `asama-12b-kayit-rapor` | #16 | main'de |
| 14 – Yapay zeka (Google Gemini) | `asama-14-yapay-zeka` | #17 | main'de (`17b6cd7`) |

- Her PR'da CI'nin üç işi de geçti: Backend, Frontend ve Docker duman testi.
- Son durumda testler: birim 714, entegrasyon 80, Vitest 181.
- İstenildiği gibi **Aşama 13'e (Bologna aktarımı) ve canlıya almaya başlanmadı.**
- Yerel demo veritabanı korunuyor.
  - Yapay zekayı denemek için BIL301'de geçici bir Bütünleme sınavı açtım. Dönem notunu etkilemesin diye deneme bitince sildim.
  - BIL301'de Vize ve dönem raporları önceki denemelerden kalma: Vize "Gönderildi", dönem "Revizyon İstendi" durumunda.
- Yerel API (`dotnet run`, 5080) yapay zeka ayarı olmadan çalışıyor, yani düğmeler "yapılandırılmadı" der.
  Gerçek anahtarla denemek için aşağıdaki "Yapay zekayı açmak" bölümüne bakın.

## Yapılanlar (kısaca)

- **12a:**
  - Roller ve yetkiler: Dekanlık, Bölüm Başkanı, Öğretim Elemanı, Yardımcı.
  - Fakülte ve bölüm yapısı; bölüm başkanı dersleri açar ve eğitmen atar.
  - Eğitmen kendi dersine yardımcı atar.
  - Dönem durumları Açık / Kapalı / Arşiv; arşiv salt okunurdur.
  - Geçici şifreler 14 karakterli ve rastgele, yalnız bir kez gösterilir.
- **12b:**
  - **İşlem kayıtları:** veri değiştiren her uç, giriş ve çıkış kaydedilir. Dekanlık hepsini, başkan kendi bölümünü, hoca kendisini ve yardımcılarını, yardımcı yalnız kendini görür. Filtrelenebilir ve Excel'e aktarılabilir.
  - **Rapor gönderme:** Taslak → Gönderildi → Revizyon İstendi. Sınav değişince rapor kendiliğinden Taslak'a döner.
  - **GANO kaldırıldı.**
  - **İyi / Orta / Kötü kağıtlar:** her gruptan n kağıt, cevaplarıyla. Ekranda, resmi formda ve ayrı Excel'de.
- **14:**
  - (a) Soru kitapçığından (PDF/DOCX) cevap anahtarı.
  - (b) Kitapçık soru ve şık eşleme önerisi; şık eşlemesi elle de girilebilir.
  - (c) Soru–öğrenme çıktısı önerisi.
  - (d) "Sınavın Değerlendirmesi" taslağı. Kaydedilen metin TF-BM-SBA-01'e yazılır.
  - Hepsi önizlemedir: öğretim elemanı onaylamadan hiçbir şey kaydedilmez.

### Yapay zekayı açmak

`.env` dosyasına (ya da ortam değişkenine) şunları yazıp API'yi yeniden başlatın:

```
YapayZeka__ApiKey=<Google AI Studio anahtarı>
YapayZeka__Model=            # boşsa gemini-flash-latest; örn. gemini-2.5-flash
```

- Anahtar yalnız `x-goog-api-key` başlığında gider. Koda, depoya ve loglara yazılmaz.
- Anahtar yoksa ya da servis hata verirse kullanıcı Türkçe bir mesaj görür ve tüm işler elle yapılabilir.

## Kararlarım

**12a / 12b**
- Roller sayısal değerle eşlendi: eski Admin artık Dekanlık, eski Öğretim Üyesi artık Öğretim Elemanı.
- Migration'da tek varsayılan fakülte ve bölüm oluşturuluyor ("Teknoloji Fakültesi / Bilgisayar Mühendisliği").
  Fakülte adından emin değilim; Dekanlık değiştirebilir.
- Dönemi Dekanlık açar. Kapalı dönemde sınav işleri sürer, yalnız yeni ders eklenmez. Arşiv geri alınamaz.
- Raporu yalnız dersin eğitmeni gönderir; yardımcı gönderemez.
- Bölüm başkanı ve Dekanlık gönderilen raporun ekranlarını salt okunur görür. Revizyonu yalnız başkan isteyebilir.
- Herhangi bir sınav değişikliği dönem raporunu da Taslak'a döndürür, çünkü her sınav dönem notunu etkiler.
- İOK kağıt sayısı kaydedilmez, adres çubuğunda (`?kagit=n`) taşınır.
- İOK grupları örtüşebilir: küçük sınıfta aynı öğrenci iki grupta görünebilir.

**14**
- Varsayılan model `gemini-flash-latest` takma adı. Google'ın model sürümleri sık değiştiği için kesin sürüm `YapayZeka__Model` ile verilir.
- **Gerçek anahtarla deneme yapılmadı**, çünkü istenmedi ve testler gerçek API'yi çağırmamalı.
  - İstek biçimi Gemini REST belgesine göre yazıldı; örnek yanıtları elle kaydettim.
  - İlk gerçek denemede kitapçık okuma kalitesine ve hata mesajlarına bakmak gerekir.
- PDF olduğu gibi gönderilir, yani taranmış kitapçığı da Gemini okur. DOCX'ten yalnız metin gider, resimler gitmez.
- Gemini'ye yalnız soru/şık metinleri, çıktı açıklamaları ve toplu sayılar gider. Öğrenci adı ve numarası hiçbir istekte yoktur; bunu bir test sınıyor.
- Önerinin uygulanma biçimi:
  - Kitapçıkta doğru cevabı işaretli olmayan sorunun anahtardaki mevcut cevabı korunur ve kullanıcıya listelenir.
  - Çıktı önerileri matrise yalnız **eklenir**; mevcut işaretler silinmez.
- Model hatalı numara, geçersiz şık eşlemesi ya da tekrar önerirse sunucu bunları atar (`OneriTemizleyici`).
- Şık eşlemesi isteğe bağlıdır. A dışındaki tüm kitapçıklarda tüm sorulara girilirse şık analizi A adlarıyla tek grupta birleşir; eksikse eskisi gibi kitapçık kitapçık gösterilir.
- İşlem kaydı:
  - Başarısız yapay zeka çağrısı da model adıyla kaydedilir.
  - Servise hiç gitmeyen reddedilmiş istek kaydedilmez (örn. yanlış dosya türü).
- Kaydedilen değerlendirme TF-BM-SBA-01'de yer aldığı için bir içerik değişikliği sayılır; gönderilmiş rapor Taslak'a döner.
- Açık uçlu sınavda soru metni yüklenmediği için çıktı önerisi yok. Değerlendirme taslağı iki sınav türünde de var.

## Rol bazlı elle test listesi

Demo hesapları:

| Hesap | Şifre | Rol |
|---|---|---|
| dekanlik@selcuk.edu.tr | Dekanlik.2026! | Dekanlık |
| bolum.baskani@selcuk.edu.tr | Baskan.2026! | Bölüm Başkanı + Öğretim Elemanı |
| hoca@selcuk.edu.tr | Hoca.2026! | Öğretim Elemanı |
| hoca2@selcuk.edu.tr | Hoca2.2026! | Öğretim Elemanı |
| yardimci@selcuk.edu.tr | Yardimci.2026! | Yardımcı |

Örnek dosyalar `tools/ornek-veri/cikti/` altında: `optik.txt`, `sinif-listesi-sube-1/2.xlsx`, `cevap-anahtari.txt`.

**Dekanlık**
- [ ] Yönetim › Dönemler: yeni dönem açılır, kapatılır, arşivlenir. Arşiv dönemde hocanın değişiklik denemesi engellenir.
- [ ] Yönetim › Bölümler: bölüm eklenir, başkan atanır, başkanın şifresi sıfırlanır (geçici şifre bir kez görünür).
- [ ] Yönetim › Raporlar: tüm bölümlerin gönderilen raporları listelenir. Rapor açılınca analiz salt okunur gelir ve revizyon düğmesi yoktur.
- [ ] Yönetim › İşlem Kayıtları: tüm kayıtlar görünür. Tarih, kullanıcı ve tür filtreleri çalışır, Excel iner.

**Bölüm Başkanı**
- [ ] Bölüm › Dersler: ders eklenir, düzenlenir, silinir, eğitmen atanır.
- [ ] Bölüm › Kullanıcılar ve Şifre Talepleri: hesap açılır (geçici şifre), talep karşılanır.
- [ ] Bölüm › Raporlar: hocanın gönderdiği rapor görünür ve açılınca salt okunurdur ("Raporlara Dön"; düzenleme ve yapay zeka düğmeleri yok).
  Kaydedilmiş "Sınavın Değerlendirmesi" metni okunur.
- [ ] Revizyon iste (açıklamayla). Hocanın Raporlar kartında "Revizyon İstendi" ve açıklama görünür.
- [ ] Bölüm › İşlem Kayıtları: yalnız kendi bölümünün kayıtları görünür.

**Öğretim Elemanı (hoca)**
- [ ] Ders sayfası › Yardımcılar: bölümdeki yardımcı derse atanır ve çıkarılır.
- [ ] Yeni çoktan seçmeli sınav: 5 adım örnek dosyalarla tamamlanır, analiz açılır.
- [ ] Yapay zeka **yapılandırılmamışken**:
  - Cevap anahtarındaki "Soru Kitapçığından (Yapay Zeka)" sekmesi "yapılandırılmadı" der, diğer üç yol çalışır.
  - Eşleme ve çıktı adımında yapay zeka düğmesi görünmez.
  - Analizdeki "Sınavın Değerlendirmesi" kartında "Elle Yaz" çalışır ve metin resmi formda (TF-BM-SBA-01) görünür.
- [ ] Yapay zeka **anahtarla açıkken**:
  - [ ] PDF kitapçık yüklenir. Önizlemede soru, şık ve doğru cevap düzeltilir; okunamayan soru sarıdır.
    "Onayla ve Anahtara Aktar" sonrası anahtar dolar ve işaretsiz sorular listelenir.
  - [ ] Aynısı DOCX kitapçıkla yapılır.
  - [ ] B kitapçığı da okutulur. 5. adımda "Yapay Zekayla Öner" A karşılıklarını ve şık eşlemelerini doldurur.
    Hatalı şık eşlemesi (örn. "AAB") kırmızı görünür ve kaydı engeller.
  - [ ] Çıktılar yazılır. "Soruları Yapay Zekayla Eşleştir" öneri tablosu getirir; satır kaldırılır ya da çıktısı değiştirilir. "Matrise Ekle" mevcut işaretleri silmez.
  - [ ] Analizde "Yapay Zekayla Taslak Üret" ile taslak gelir ("kontrol edin" uyarısıyla). Düzenlenip kaydedilir ve resmi formda görünür.
  - [ ] Yanlış anahtar ya da model adıyla Türkçe hata mesajı çıkar. İşlem kayıtlarında çağrı "Model: … · Başarısız: …" olarak görünür.
- [ ] Raporlar kartı: sınav analizi gönderilir. Sınavda bir değişiklik (örn. değerlendirme kaydı) raporu Taslak'a döndürür.
- [ ] Analiz › İyi / Orta / Kötü Kağıtlar: kağıt sayısı değiştirilince tablo, resmi form ve İOK Excel'i aynı sayıyı kullanır.
- [ ] Kullanıcı menüsü › İşlem Kayıtlarım: kendi kayıtları ve yardımcısının kayıtları görünür.

**Yardımcı**
- [ ] Atandığı dersin sınav adımlarında çalışır (yapay zeka düğmeleri dahil). Rapor gönderemez, yardımcı atayamaz.
- [ ] İşlem Kayıtlarım: yalnız kendi kayıtları görünür. Kendi işlemleri kendi adıyla yazılmıştır.
