# SDS – Çalışma özeti (v3: Aşama 17 – Bologna sitesinden ders verisi, merge bekliyor)

## Sabah için: Aşama 17 – Bologna sitesinden otomatik ders verisi (14 Aralık 2026 gecesi)

**Durum:** `asama-17-bologna-web` dalında bitti, **commit'lendi ama push edilmedi, PR açılmadı, merge edilmedi** (istediğiniz gibi).
Bütün testler yerelde geçiyor. Onay verirseniz push edip PR açarım, CI geçince merge ederim.
Çalışma ağacı şu an bu dalda (`git checkout main` ile main'e dönülür).

### 1. Site incelemesi (~12 dakika, giriş gerekmedi)

Bilgi Paketi: **https://bologna.selcuk.edu.tr** (ASP.NET MVC, herkese açık). Teknoloji Fakültesi › Bilgisayar Mühendisliği (Lisans),
program kodu `teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans`.

| İstenen bilgi | Nerede | Var mı |
|---|---|---|
| Program listesi | `/tr/partialBirimListele/?id=lisans` (Birimler › Lisans sayfasının AJAX ile yüklediği parça) | Var: fakülte › bölüm › program |
| Ders listesi: kod, ad, yarıyıl, AKTS, zorunlu/seçmeli, koordinatör | `/tr/Dersler/{program}` ("Dönem 1–8" tabloları) | Var. 118 ders: 44 zorunlu, 74 seçmeli |
| Teorik/uygulama saati | Ders ayrıntısı `/Home/IDersAyrinti?id=..&lang=tr&programId=..` | Var (örn. "3 / 1") |
| Öğretim elemanı adı | Ders ayrıntısı, "DERS ÖĞRETİM ÜYELERİ" (Öğretim Elemanı / Koordinatör) | Var, **unvanlı ad**. Seçmelilerde yalnız Koordinatör |
| Öğrenme çıktıları | Ders ayrıntısı, "DERS ÖĞRENİM ÇIKTILARI" (D.Ö.Ç.1…) | Var. 3 seçmeli derste girilmemiş |
| Ulusal kredi | – | **Yok** (yalnız AKTS) |
| Öğretim türü (NÖ/İÖ), e-posta | – | **Yok** |

`robots.txt` yok. Bu gece siteye toplam ~180 istek gitti (inceleme ~12, iki tam okuma ~166), en fazla 3'ü aynı anda.

### 2. Docker demoda uçtan uca deneme (gerçek siteyle)

Önce yedek: `../sds-yedekler/sds-20261214-023847-bologna-web-oncesi.sql`. Akademik yıl 2026-2027 (demoda Güz açık, Bahar açılmamış).

| Deneme | Okuma | Sonuç |
|---|---|---|
| API, yalnız zorunlu | 44 ders, ~70 sn, ilerleme 0/44 → 44/44 | 44 ders ve **304 öğrenme çıktısı** okundu, 0 hata. Güz: 23 ders yeni; Bahar: 21 ders atlanacak (dönem kapalı). 89 hoca–ders ilişkisi, 23 farklı hoca: **0 eşleşen**, 23 "e-posta gerekli". Unvanların hepsi tanındı (Prof. Dr. 6, Doç. Dr. 9, Dr. Öğr. Üyesi 4, Öğr. Gör. 3, Öğr. Gör. Dr. 1) |
| Tarayıcı (Playwright), seçmeliler dahil | 118 ders, ~178 sn, "x / 118 ders kontrol edildi" | 118 ders, **771 öğrenme çıktısı**, 25 hoca (0 eşleşen, 25 "e-posta gerekli"), 0 hata, konsol hatası 0. Uyarı: 3 dersin Bologna'da çıktısı yok (3301669, 3301775, 3301776). **Uygulandı:** 68 ders açıldı (Güz), 771 çıktı eklendi, 0 hesap, 0 atama |
| Eksik e-posta şablonu | – | İndi: Dersler 118, ÖğrenmeÇıktıları 771, Personel 25 (e-posta/personel no boş), DersAtamaları 163 |
| Şablonla tamamlama | 1 hocanın e-postası (`hoca.deneme@ornek.test`) yalnız Personel sayfasına yazıldı, öbür hocalar silindi | Excel önizlemesi: 1 yeni hesap, 1 yeni atama (Güz), 1 atlanacak (Bahar), 0 hata. **Uygulanmadı** |

- **Neden 0 eşleşme:** demo kullanıcıları uydurma adlı. Gerçek hocaların adıyla demo hesabı açmak istemedim. Eşleşme birim ve entegrasyon testlerinde doğrulandı.
  Canlıda bölüm başkanı kullanıcıları açtıysa (ya da Excel ile tamamladıysa) sonraki okumada adlarıyla eşleşirler.
- Deneme bitince demo veritabanı **deneme öncesi yedeğe geri döndürüldü** (2 ders, 5 kullanıcı, 2 sınav). Denemeden sonraki hâlin yedeği:
  `../sds-yedekler/sds-20261214-024450-bologna-web-denemesi-sonrasi.sql`. Uygulama son kodla yeniden kuruldu, sunucular açık (http://localhost).
- Siteye ulaşılamazsa: "Bologna sitesine (…) ulaşılamadı. Bir süre sonra yeniden deneyin ya da ders verisini Excel şablonuyla aktarın…" ve
  "Excel Şablonuyla Aktar" düğmesi (testte sınandı, gerçek kesinti yaşanmadı).

### 3. Yapılanlar

- **Backend**
  - `IDersVeriKaynagi` genişledi: `Kod`, `OkuAsync(DersKaynagiIstegi, IProgress<KaynakIlerlemesi>?)`. `ExcelDersVeriKaynagi` aynen çalışıyor.
    `DersVerisi`'ne isteğe bağlı `Hocalar`, `Uyarilar`, `Etiket`.
  - `BolognaWebDersVeriKaynagi` (Infrastructure/Bologna): en fazla 3 eşzamanlı istek, 20 sn zaman aşımı, bir yeniden deneme, ilerleme bildirimi.
    `BolognaSayfalari`: AngleSharp ile ayrıştırma (site biçimi değişirse yalnız bu sınıf değişir).
  - Ayarlar: `Bologna__TemelAdres` (varsayılan `https://bologna.selcuk.edu.tr`), `Bologna__EsZamanliIstek` (1–3), `Bologna__ZamanAsimiSaniye`,
    `Bologna__Programlar__<bölüm kimliği>` (program kodu; boşsa fakülte ve bölüm adından bulunur).
  - `HocaEslestirici` ve `HocaAdi` (Application, saf): unvan ayrıştırma, Türkçe normalize ad anahtarı, bölüm kullanıcılarıyla eşleştirme,
    eksik e-posta şablonunun verisi.
  - Arka plan okuma işleri: `IKaynakOkumaIsleri` / `KaynakOkumaIsleri`.
  - `DersAktarimServisi`: önizleme/uygulama artık okunmuş veriden de çalışıyor (Excel yolu aynı). Önizlemeye `EpostaGerekenler`, `EslesenHoca` eklendi.
  - Uçlar: `POST /api/bolumler/{id}/ders-aktarimi/bologna`, `GET …/bologna/{isId}?yil=`, `GET …/bologna/{isId}/eksik-eposta-sablonu`,
    `POST …/bologna/{isId}/uygula`. Okuma başlatma işlem kaydına yazılmaz (veri değiştirmez), uygulama yazılır.
  - Excel şablonu: DersAtamaları'na isteğe bağlı "Ad Soyad" sütunu. E-posta hücresi boşsa kişi adından Personel sayfasında bulunur,
    böylece bölüm başkanı e-postayı yalnız Personel sayfasına yazar.
- **Arayüz:** aktarım sayfasında kaynak seçimi (Bologna Sitesinden / Excel Şablonundan), "Seçmeli dersleri de al", ilerleme çubuğu,
  hata durumunda "Excel Şablonuyla Aktar", eşleşen hoca sayısı, "E-posta gerekli" kartı ("Eksik E-postaları Excel ile Tamamla",
  "Doldurulmuş Dosyayı Yükle"). Uygulama içi bilgi metni ve bölüm başkanı turundaki adım güncellendi.
- **Testler** (gerçek site çağrılmıyor): `backend/tests/TestVerisi/Bologna/` altında kaydedilmiş sayfalar. Ders listesi 5 derse kısaltıldı,
  hoca adları sahte adlarla değiştirildi. Birim 741 → **765**, entegrasyon 92 → **94**, Vitest 280 → **281**. `dotnet build` 0 uyarı, lint ve build temiz.
- **Belgeler:** README (Bologna sitesinden aktarım bölümü, demo adımı, ortam değişkenleri), `.env.example`, ILERLEME (Aşama 17).
  **Kılavuz ve teslim e-postası değiştirilmedi.**
- **Bağımlılık:** AngleSharp 1.11.1. İlk denediğim 1.1.2'de bilinen orta düzey açık vardı (NU1902), güncel sürüme geçildi.

### 4. Kararlarım (değiştirmek isterseniz söyleyin)

1. **Seçmeli dersler varsayılan olarak alınmaz** (kutucukla alınır). 74 seçmelinin hepsi her yıl açılmıyor; hepsini açmak ders panolarını doldurur.
2. **Yarıyıl → dönem:** tek yarıyıl Güz, çift Bahar; sınıf = ⌈yarıyıl/2⌉ (Excel aktarımıyla aynı).
3. **Kredi boş:** sitede ulusal kredi yok. Teorik/uygulama saati okunuyor ama sistemde alanı yok. İsterseniz kredi = teorik + uygulama/2
   (yaygın YÖK hesabı) yazılabilir. Kural uydurmamak için yapmadım, karar sizin.
4. **Hangi hoca atanır:** dersin "Öğretim Elemanı" satırları; yoksa koordinatör (seçmelilerde yalnız koordinatör var). Hepsi Öğretim Elemanı rolüyle.
5. **Eşleştirme yalnız tam adla** (unvan, büyük/küçük harf ve Türkçe karakter farkı gözetilmez; "Zeynep Kaya Öztürk" = "ZEYNEP KAYA OZTURK").
   Benzer ad tahmini yapılmadı (yanlış kişiye ders atamamak için). Bölümde aynı adla iki kullanıcı varsa eşleşmez. Yalnız aynı bölümün kullanıcılarına bakılır.
   Eşleşen kişinin bilgileri değiştirilmez, gerekirse yalnız Öğretim Elemanı rolü eklenir.
6. **Ders adları Bologna'daki gibi büyük harfle** gelir ("MATEMATİK-1"). Otomatik başlık düzenine çevirmedim (kısaltma ve özel adları bozabilir).
7. **Ayrıntısı alınamayan ders hata sayılır** ve uygulamayı engeller (yarım çıktıyla aktarmamak için). Yeniden okumak yeter.
8. **Okumalar bellekte, 30 dakika:** uygulama yeniden başlarsa (Render'da uykudan uyanınca) okuma yeniden yapılır. Bölümde aynı anda tek okuma çalışır.
9. **Program bulma:** fakülte ve bölüm adı sitedeki lisans programlarıyla karşılaştırılır. Bulunamazsa `Bologna__Programlar__<bölüm kimliği>` ayarı önerilir.
10. Bahar dönemi kapalıyken Bahar derslerinin çıktıları kataloğa yine eklenir. Aşama 13'teki davranış korundu.

### 5. Sizden gerekenler

- Onay: `asama-17-bologna-web` push → PR → CI → merge.
- Karar: seçmeli varsayılanı, kredi hesabı (madde 3), ders adlarının yazımı (madde 6).
- Canlıda Render'dan `bologna.selcuk.edu.tr`'ye erişim denenmedi (yerelden çalışıyor). Canlıya alınca bir kez "Bologna'dan Oku" denemek yeterli.
  Ek ortam değişkeni gerekmiyor.

---

# Önceki özet (v2: Aşama 12–16 tamamlandı, teslim e-postası taslağı hazır)

Önceki özetler: `git show 58f3877:docs/ozet.md` (v1 sonu), `git show 71b84f6:docs/ozet.md` (12a yarım kaldığı an), `git show f779f28:docs/ozet.md` (14 sonu),
`git show 024eaf8~2:docs/ozet.md` (15 sonu).
Gereksinimler: `docs/GEREKSINIMLER-v2.md` (çelişkide v2 geçerli). Ayrıntılı ilerleme: `docs/ILERLEME.md`.

## Sabah için kısa durum (13 Aralık 2026 gecesi)

Gece verdiğiniz sıraya göre hepsi bitti, hepsi CI'den geçip main'e merge edildi. Çözemediğim, merge edilmeden bırakılan bir iş yok.

| Aşama | Branch | PR | Durum |
|---|---|---|---|
| 12a – Roller, bölüm, yardımcı, dönem durumu, güvenli şifreler | `asama-12a-roller` | #15 | main'de |
| 12b – İşlem kayıtları, rapor gönderme, GANO'nun kaldırılması, İOK kağıtlar | `asama-12b-kayit-rapor` | #16 | main'de |
| 14 – Yapay zeka (Google Gemini) | `asama-14-yapay-zeka` | #17 | main'de |
| 15 – Rol turları, temiz kurulum, canlıya alma hazırlığı | `asama-15-tur-kurulum-canli` | #18 | main'de |
| 15b – Gemini'nin gerçek anahtarla denenmesi ve düzeltmeler | `asama-15b-gemini-deneme` | #19 | main'de |
| 13 – Bologna ders verisi aktarımı (Excel şablonu) | `asama-13-bologna` | #20 | main'de |
| 16 – Dört rolün kullanım kılavuzu (Markdown + Word, ekran görüntülü) | `asama-16-kilavuz` | #21 | main'de |
| Teslim e-postası taslağı + bu özet | (main, yalnız `docs/`) | – | main'de |

- Testler: birim 741, entegrasyon 92, Vitest 280. CI'nin üç işi (Backend, Frontend, Docker duman testi) her PR'da geçti.
- `sds-deneme:asama15` imajı silindi. `.env`'deki boş ikinci `YapayZeka__ApiKey=` satırı silindi (doluyu ezmesin diye), dolu olan duruyor.
- **Anahtar hiçbir dosyaya, loga ya da commit'e yazılmadı.** Depo, betik çıktıları ve konteyner logları tarandı.
- **Sunucular açık:** Docker'da `db` ve `uygulama` çalışıyor (http://localhost), yapay zeka anahtarla açık.
  Demo verisi temiz kuruldu (kılavuz çekimlerinden sonra yeniden), BIL301'de Vize ve Final tamamlanmış, raporlar Taslak.
- Demo veritabanı yedekleri `../sds-yedekler/` altında (her yıkıcı işlemden önce alındı: `*-gemini-oncesi.sql`, `*-bologna-oncesi.sql` ve `demo-veri-hazirla.sh`'nin aldıkları).
- Gerçek canlıya alma **yapılmadı** (birlikte yapacağız, aşağıda sizden gerekenler).

### 1. Gemini gerçek deneme (PR #19)

`tools/ornek-veri/kitapcik/` altında `cevap-anahtari.txt`'e uyan 25 soruluk BIL301 A ve B kitapçıkları üretildi (PDF + DOCX, cevaplı ve cevapsız nüsha). `gercek-veri/` altında kitapçık yoktu.
Deneme Docker'daki demo üzerinde, BIL301'de geçici bir Bütünleme sınavıyla yapıldı (sonra silindi).

| Özellik | Sonuç |
|---|---|
| (a) Kitapçıktan anahtar: cevaplı A/B × PDF/DOCX | 4 dosyada da 25/25 soru, şık, doğru cevap ve puan doğru (22–67 sn) |
| (a) Cevapsız nüsha | Cevaplar doğru biçimde boş bırakıldı, uydurma yok (54 sn) |
| (b) A/B soru + şık eşleme | Sorular 25/25. Şıklar önce 22/25'ti (3 soruda şıklar karıştı). **Düzeltme:** metni birebir aynı sorular artık yapay zekasız, kesin eşleniyor → 25/25, 0,5 sn |
| (b) Metni değiştirilmiş 2 soruyla | Kalan sorular kesin, değişenler Gemini'den: doğru (38 sn). Şıkkı değişen soruda şık eşlemesi boş bırakıldı (doğru davranış) |
| (c) Soru–çıktı önerisi | 23 anlamlı öneri. 19 ve 24. soru "iki çıktıya da uymuyor" gerekçesiyle boş geldi. **Düzeltme:** gerekçe zorunlu, önerisiz sorular gerekçesiyle listede ve işaretsiz |
| (d) Değerlendirme taslağı | Tüm sayılar analizle tutarlı (24 sn) |

Diğer düzeltmeler: Gemini bir kez 503 döndürdü ve bir kez bozuk JSON verdi. Artık 500/502/503/504'te bir kez yeniden deneniyor, bozuk yanıtta logda yalnız tanı bilgisi (bitiş nedeni, uzunluk, hata konumu) var, içerik yok.
Kitapçık okumada gereksiz "sayfa sonu" uyarıları istemle kesildi.

### 2. Aşama 13 – Bologna (PR #20)

- Bölüm Yönetimi › Bölüm Dersleri › **"Bologna'dan Ders Verisi Aktar"**: boş şablon indirme, yükleme, önizleme, sistemle karşılaştırma
  (yeni / değişen / aynı / kaynakta yok / atlanacak), hatalar sayfa ve satır numarasıyla, bölüm başkanı onayı, tek işlemde uygulama
  (ders + öğrenme çıktısı + hesap + ders atama), geçici şifre listesinin tek seferlik Excel'i (sunucuda saklanmıyor).
- `IDersVeriKaynagi` arkasında `ExcelDersVeriKaynagi`. Gerçek Bologna biçimi gelince yeni bir kaynak sınıfı + DI kaydı yeterli.
- Dolu örnek: `tools/ornek-veri/bologna/ornek-ders-verisi.xlsx` (7 ders, çıktılar, 7 kişi, 11 atama; `dotnet run -- bologna`).
- Demo üzerinde tarayıcıyla uçtan uca denendi: 3 ders açıldı, 2 güncellendi, 18 çıktı, 4 hesap, 6 atama, şifre listesi indi.
  (Sonra demo verisi yeniden kurulduğu için bu aktarım demo'da yok. Örnek dosyayla kendiniz deneyebilirsiniz.)

### 3. Aşama 16 – Kılavuzlar (PR #21)

- `docs/kilavuz/`: Dekanlık, Bölüm Başkanı, Öğretim Elemanı, Yardımcı. Her biri Markdown + Word (görseller gömülü, içindekiler, çerçeveli tablolar).
  İçerik: amaç, işlem sırası, giriş ve ilk şifre, ekran ekran işlemler, düğme tabloları, dikkat edilecekler, olası hata mesajları (sunucudaki gerçek metinler).
- 54 ekran görüntüsü (`docs/kilavuz/ekranlar/`), Playwright ile demo verisinden. Yeniden çekmek ve Word'ü yeniden üretmek: `tools/kilavuz/README.md`.
- **Word dosyalarını gözle kontrol edemedim** (makinede Word/LibreOffice yok). Yapıyı python-docx ile denetledim (tüm görseller gömülü), ama bir kez açıp bakmanızı öneririm.

### 4. Teslim e-postası taslağı

`docs/teslim-eposta.md`: hocanın belgesindeki 8 başlık (proje bilgileri, GitHub, canlı bağlantı, ilk hesaplar, düzeltmeler, video, kılavuzlar, tamamlanamayanlar).
"Tespit edilen eksiklik – Yapılan düzeltme – Son durum" tablosu belgedeki **12 ortak madde** (`~/Downloads/BMU_Proje_SonKontroller_ve_Teslim_Gereksinimleri.pdf`'den) ve sözlü geri bildirimlerle.
Köşeli parantezli yerleri siz dolduracaksınız: grup / öğrenci bilgileri, canlı adres, başlangıç hesaplarının e-postaları, video bağlantısı.

Gözden geçirmenizi istediğim noktalar:
- **Madde 12 (Bilgi İşlem Yöneticisi, isteğe bağlı)** yapılmadı. Tamamlanamayanlara gerekçesiyle yazdım.
- **Sözlü geri bildirimler** bölümünü GEREKSINIMLER-v2'den çıkardım (GANO, temiz kurulum, canlı, kullanılabilirlik). Sunumda başka bir şey söylendiyse ekleyin.
- Belgede **sesli tanıtım videosu** da isteniyor. Onu sizin çekmeniz gerekiyor. Kılavuzlardaki işlem sırası senaryo olarak kullanılabilir.

## Canlıya almada sizden gerekenler

1. **Neon:** hesap ve Frankfurt bölgesinde bir proje, doğrudan (pooling'siz) bağlantı dizesi.
2. **Render:** hesap ve GitHub deposuna erişim izni (Blueprint `render.yaml`'ı okur, `autoDeploy: false`).
3. **Başlangıç hesapları:** Dekanlık ve Bilgisayar Mühendisliği bölüm başkanı için gerçek e-posta adresleri ve birer geçici şifre (en az 12 karakter, harf ve rakam).
   Hocaya e-postada bu adresler yazılacak, şifreler ilk girişte değişecek.
4. **Gemini anahtarı:** `.env`'deki anahtarı Render'da `YapayZeka__ApiKey` ortam değişkeni olarak girmeniz (ben girmedim, depoda da yok).
   Ücretsiz kota canlıda yeterli olmalı. İsterseniz canlı için ayrı bir anahtar açın.
5. Canlı adres çıkınca: `docs/teslim-eposta.md`'deki boşlukları doldurmak ve temiz sistemde iki başlangıç hesabıyla bir kez giriş denemek (ilk şifre değişimi + tur).
6. Video (sizde) ve e-posta gönderimi.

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

- **15:**
  - **Rol turları:** dört rol için adım adım tanıtım (driver.js). Çalışma alanının giriş sayfası ilk açılınca bir kez, sonra kullanıcı menüsü › Turu Başlat.
    Metinler tek dosyada: `frontend/src/features/tur/turMetinleri.ts`; bilgi kutularıyla aynı yazım kurallarını test denetliyor.
  - **Temiz kurulum:** varsayılan artık temiz. Boş veritabanında yalnız Dekanlık ve Bilgisayar Mühendisliği bölüm başkanı açılır; e-posta ve geçici
    şifre ortam değişkenlerinden (`Tohumlama__DekanlikEposta/Sifre`, `Tohumlama__BolumBaskaniEposta/Sifre`), ilk girişte şifre değiştirme zorunlu.
    Demo hesaplarını yalnız `demo-baslat.sh` ve `demo-veri-hazirla.sh` açar (`Tohumlama__DemoVeri=true`).
  - **Canlıya alma hazırlığı:** kök `Dockerfile` tek imaj (API derlenmiş arayüzü sunar, nginx kalktı), `render.yaml`, Neon bağlantı adresi
    (`postgresql://...?sslmode=require`) doğrudan kullanılabilir. README › "Canlıya alma (Render + Neon)" adım adım ve ortam değişkenleri tablosu.

### Canlıya alırken sizden gerekenler

1. Neon hesabı ve Frankfurt bölgesinde bir proje; doğrudan (pooling'siz) bağlantı dizesi.
2. Render hesabı ve GitHub deposuna erişim izni (Blueprint `render.yaml`'ı okur).
3. Dekanlık ve bölüm başkanı için gerçek e-posta adresleri ve birer geçici şifre (en az 12 karakter, harf ve rakam).
4. İsteğe bağlı: Google AI Studio anahtarı (`YapayZeka__ApiKey`).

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
- Gerçek anahtarla deneme 15b'de yapıldı (yukarıda). Testler yine gerçek API'yi çağırmıyor, kaydedilmiş yanıtlar kullanılıyor.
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

**15**
- `Tohumlama__DemoVeri` varsayılanı `false`. Yanlışlıkla demo hesaplarının canlıya girmesi, eksik ayarla açılmamaktan daha kötü olduğu için
  temiz kurulumda başlangıç değişkenleri eksikse API açılmaz ve eksikleri listeler.
- Elle verilen geçici şifre en az 12 karakter (rastgele üretilen geçici şifrelerle aynı düzey), harf ve rakam içermeli.
- Başlangıç bölüm başkanı yalnız Bölüm Başkanı rolüyle açılır. Ders de verecekse Bölüm Kullanıcıları'ndan kendine Öğretim Elemanı rolü ekler.
- Kullanıcısı olan veritabanına başlangıç hesabı eklenmez, var olanlar değiştirilmez. Bu yüzden yerel demo veritabanınız etkilenmez.
- Tek imaja geçince nginx kalktı. Docker Compose da aynı imajı kullanıyor, yani yerelde denediğiniz imaj canlıdakiyle aynı.
  Bir yan kazanç: nginx'in 8 MB yükleme sınırı kalktı, 15 MB'lık soru kitapçığı Docker'da da yüklenebiliyor.
- Sıkıştırma yalnız arayüz dosyalarında açık. API yanıtları (token, öğrenci verisi) sıkıştırılmıyor (BREACH riskine karşı).
- Tur görülme durumu tarayıcıda (localStorage) saklanıyor, sunucuda değil. Böylece migration gerekmedi. Başka bir tarayıcıda tur bir kez daha açılabilir.
- Hem öğretim elemanı hem bölüm başkanı olan kullanıcı iki tur görür: önce Derslerim'de, Bölüm Yönetimi'ni ilk açınca da başkan turunu.
- `render.yaml`'da `autoDeploy: false`: main'e her merge canlıya çıkmasın, yayın elle yapılsın.

**15b**
- Kitapçık metinleri birebir aynıysa (normalize: Unicode, boşluk, büyük/küçük harf) Gemini hiç çağrılmıyor. Soru kökü tek olmalı, aynı kökte iki soru varsa yapay zekaya bırakılıyor.
- Yeniden deneme yalnız bir kez ve 3 sn bekleyerek (`YapayZeka__YenidenDenemeBekleme`). 429 (kota) yeniden denenmiyor, kullanıcıya mesaj gidiyor.

**13**
- "Tür" sütunu öğretim türü (NÖ / İÖ / NÖ+İÖ) olarak yorumlandı. Zorunlu / seçmeli bilgisi sistemde tutulmuyor. Gerçek Bologna verisinde farklıysa söyleyin.
- Sınıf yarıyıldan hesaplanıyor (⌈yarıyıl / 2⌉).
- Aktarım **hiçbir şeyi silmez**, rol almaz, atama kaldırmaz. "Kaynakta yok" yalnız bilgi. Silmenin toplu yapılması tehlikeli olduğu için elle.
- Dönemi açılmamış ya da kapalı dönemin dersleri atlanıyor (uyarıyla), ama o derslerin öğrenme çıktıları yine yazılıyor (çıktılar ders koduna bağlı, döneme değil).
- Öğrenme çıktıları ders kodu düzeyinde, sıra numarasıyla eşleniyor. Metni değişen çıktının sürümü artıyor. Eski sınavların kopyası değişmiyor.
  Elle girilmiş sırasız ve aynı metinli çıktı kimliğini koruyup sıra alıyor.
- Başka bölümde kayıtlı e-posta hata. Pasif hesap aktifleştirilmiyor, uyarı veriliyor.
- Önizleme ile uygulama arasında veri değişirse (parmak izi) uygulama reddediliyor.
- 5. adımdaki "Öğrenme Çıktılarını Getir" listesi Bologna çıktılarını (kullanılmamış olsalar da) sırasıyla en üstte, "Bologna ÖÇn" etiketiyle gösteriyor.

**16**
- Kılavuzlarda ortak bölüm (giriş, ilk şifre, şifremi unuttum, ekran düzeni, çıkış) dördünde de tekrar ediyor. Her kılavuz tek başına verilebilsin diye.
- Yardımcı kılavuzu kısa tutuldu. Sınav adımları için Öğretim Elemanı kılavuzuna yönlendiriyor (işlemler aynı).
- Ekran görüntüleri 256 renge indirildi (6,4 MB → 2,3 MB, gözle fark yok). Word dosyaları toplam ~3 MB.
- Görüntülerdeki geçici şifre, çekim için açılıp sonra silinen sahte bir hesaba ait.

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

**Turlar ve temiz kurulum (Aşama 15)**
- [ ] Her demo hesabıyla ilk girişte rolün turu açılır. İleri/Geri çalışır, Bitir ya da × ile kapanır, sayfa yenilenince yeniden açılmaz.
- [ ] Kullanıcı menüsü › Turu Başlat, başka bir sayfadayken bile turu alanın giriş sayfasında yeniden açar.
- [ ] `bolum.baskani@` önce Derslerim turunu, Bölüm Yönetimi'ni ilk açınca başkan turunu görür.
  Turu yeniden görmek için tarayıcıda `localStorage`'dan `sds.tur.` ile başlayan kayıtları silin.
- [ ] Temiz kurulum: boş bir veritabanıyla (`Tohumlama__*` değişkenleri dolu) açılır. Yalnız iki hesap vardır, ikisi de ilk girişte şifre değiştirir, sonra tur açılır.
- [ ] `docker compose up --build`: tek imaj, http://localhost hem arayüzü hem `/api`'yi sunar.

**Dekanlık**
- [ ] Yönetim › Dönemler: yeni dönem açılır, kapatılır, arşivlenir. Arşiv dönemde hocanın değişiklik denemesi engellenir.
- [ ] Yönetim › Bölümler: bölüm eklenir, başkan atanır, başkanın şifresi sıfırlanır (geçici şifre bir kez görünür).
- [ ] Yönetim › Raporlar: tüm bölümlerin gönderilen raporları listelenir. Rapor açılınca analiz salt okunur gelir ve revizyon düğmesi yoktur.
- [ ] Yönetim › İşlem Kayıtları: tüm kayıtlar görünür. Tarih, kullanıcı ve tür filtreleri çalışır, Excel iner.

**Bölüm Başkanı**
- [ ] Bölüm › Dersler: ders eklenir, düzenlenir, silinir, eğitmen atanır.
- [ ] Bölüm › Dersler › Bologna'dan Ders Verisi Aktar: boş şablon iner. `tools/ornek-veri/bologna/ornek-ders-verisi.xlsx` önizlenir
  (Bahar dönemi açık değilse Bahar dersleri "Atlanacak"). Onayla ve Uygula → şifre listesi iner, yeni hesaplarla giriş yapılır, dersler hocaların panosunda görünür.
  Aynı dosya ikinci kez önizlenince her şey "Aynı" ve uygulanamaz. Bir hücreyi bozunca hata sayfa ve satırıyla çıkar.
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
