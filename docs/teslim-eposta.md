# Teslim e-postası taslağı

> Köşeli parantezli `[…]` yerleri göndermeden önce doldurun. Geçici şifreleri e-postaya yazmak yerine ayrı bir kanaldan iletmeniz daha güvenlidir.
> Kılavuzların Word dosyalarını (`docs/kilavuz/*.docx`) e-postaya ek olarak koyun.

---

**Konu:** Sınav Başarısı Analiz ve Değerlendirme Sistemi – Proje Teslimi ([Grup adı / numarası])

Hocam merhaba,

Sınav Başarısı Analiz ve Değerlendirme Sistemi projemizin son halini, "Proje Son Kontroller ve Teslim Gereksinimleri" belgesindeki maddelere göre tamamlayarak teslim ediyoruz.

## 1. Proje bilgileri

| | |
|---|---|
| Proje | Sınav Değerlendirme Sistemi (SDS) – Selçuk Üniversitesi Teknoloji Fakültesi |
| Grup / öğrenciler | [Ad Soyad – Öğrenci No], [Ad Soyad – Öğrenci No] |
| Teknolojiler | ASP.NET Core 8 Web API, Entity Framework Core, PostgreSQL 16, React 18 + TypeScript (Vite, Tailwind CSS), ClosedXML (Excel), Google Gemini (yapay zeka), Docker |
| Barındırma | Render (uygulama, tek Docker imajı) + Neon (PostgreSQL) |
| Testler | 741 birim testi, 92 entegrasyon testi (gerçek PostgreSQL ile), 280 arayüz testi; her değişiklikte GitHub Actions ile otomatik çalışır |

## 2. Bağlantılar

| | |
|---|---|
| GitHub kaynak kodu | https://github.com/Leidensie/sinav-degerlendirme-sistemi |
| Canlı sistem | https://sds-k7tj.onrender.com |
| Sesli tanıtım videosu | [Google Drive bağlantısı] |
| Kullanıcı kılavuzları | E-postanın ekinde (Word). Depoda: `docs/kilavuz/` (Dekanlık, Bölüm Başkanı, Öğretim Elemanı, Yardımcı) |

Kurulum, çalıştırma, ortam değişkenleri ve yapay zeka yapılandırması README dosyasında anlatılmıştır. API anahtarları, şifreler ve gerçek kişi verileri depoda yoktur, yalnız ortam değişkenlerinden okunur.

Sistem ücretsiz sunucuda çalıştığı için bir süre kullanılmazsa uyku moduna geçer. İlk açılış yaklaşık 1 dakika sürebilir.

## 3. İlk yönetici hesapları

Canlı sistem temiz kurulumla başlatılmıştır: demo kullanıcı, deneme dersi, örnek öğrenci ya da test sınavı yoktur. Yalnız aşağıdaki başlangıç hesapları vardır. İlk girişte şifre değiştirmek zorunludur.

| Rol | Kullanıcı adı (e-posta) | Geçici şifre |
|---|---|---|
| Dekanlık | [dekanlik@…] | [ayrıca iletilecek] |
| Bölüm Başkanı (Bilgisayar Mühendisliği) | [bolum.baskani@…] | [ayrıca iletilecek] |

Öğretim elemanı ve yardımcı hesaplarını bölüm başkanı açar: tek tek (**Bölüm Kullanıcıları › Kullanıcı Ekle**) ya da dersler ve atamalarla birlikte toplu olarak (**Bölüm Dersleri › Bologna'dan Ders Verisi Aktar**, örnek dosya depoda `tools/ornek-veri/bologna/ornek-ders-verisi.xlsx`). Sistemi örnek verilerle denemek için depodaki örnek optik dosyası, sınıf listesi ve soru kitapçıkları `tools/ornek-veri/` altındadır.

## 4. Bildirilen eksiklikler ve yapılan düzeltmeler

### 4.1. "Proje Son Kontroller ve Teslim Gereksinimleri" belgesindeki ortak maddeler

| # | Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|---|
| 1 | Rollerin görev ve yetki sınırları belgedeki tanımla uyuşmuyordu (Admin / Öğretim Üyesi rolleri vardı). Yetki yalnız menü düzeyindeydi. | Dört rol: **Dekanlık**, **Bölüm Başkanı**, **Öğretim Elemanı**, **Yardımcı Öğretim Elemanı**. Fakülte ve bölüm yapısı eklendi. Her API ucunda sunucu tarafında rol, bölüm ve ders kapsamı denetleniyor. Bölüm başkanı başka bölümün verisine erişemiyor. Öğretim elemanı kendi dersine yardımcı atıyor, yardımcı yalnız atandığı derste aynı sınav işlemlerini yapıyor. Dekanlığın merkezi ayarları (dönem, harf notu, ağırlıklar, optik form) tüm bölümlere uygulanıyor. | Tamamlandı. Yetkisiz isteklerin API'den 403 döndüğü entegrasyon testleriyle doğrulandı. |
| 2 | İlk şifreler kurala dayalıydı (tahmin edilebilir). | İlk ve sıfırlanan şifreler rastgele (14 karakter, harf + rakam + sembol), yalnız bir kez gösteriliyor. İlk girişte ve her sıfırlamadan sonra şifre değiştirme zorunlu. "Şifremi unuttum" talebini öğretim elemanı ve yardımcı için bölüm başkanı, bölüm başkanı için Dekanlık onaylıyor. Toplu hesap açmada geçici şifreler tek seferlik Excel listesiyle veriliyor. | Tamamlandı. |
| 3 | Soru kitapçığı yüklenemiyordu, cevap anahtarı yalnız elle ya da optikten girilebiliyordu. | Soru kitapçığı (PDF / DOCX) yüklenip yapay zekayla soru, şık ve işaretli doğru cevaplar okunuyor. Optikteki cevap anahtarı satırından seçme, şık şık işaretleme ve metin olarak yapıştırma yolları da var. Hangi yol kullanılırsa kullanılsın anahtar öğretim elemanına gösteriliyor, onaylanmadan değerlendirme adımına geçilmiyor. | Tamamlandı. Gerçek yapay zeka servisiyle örnek kitapçıklarda denendi: A ve B kitapçıkları, PDF ve DOCX, 25/25 soru ve cevap doğru okundu. |
| 4 | Yapay zeka entegrasyonu yoktu. | Google Gemini (ücretsiz kotalı) entegre edildi: kitapçık ayrıştırma, kitapçıklar arası soru ve şık eşleme, soru–öğrenme çıktısı önerisi, genel değerlendirme metni. Anahtar yalnız ortam değişkeninde (`YapayZeka__ApiKey`), kodda ve GitHub'da yok. Öğrenci adı ve numarası servise gönderilmiyor. Servis kapalıysa ya da hata verirse açık bir mesaj gösteriliyor, elle işlemler çalışmaya devam ediyor. Her yapay zeka çağrısı model adıyla işlem kaydına yazılıyor. | Tamamlandı, gerçek anahtarla dört özellik de denendi. |
| 5 | Ders bilgileri elle giriliyordu, Bologna aktarımı yoktu. | Bölüm başkanı için **"Bologna'dan Ders Verisi Aktar"** ekranı: ders kodu ve adı, dönem ve türü, yarıyıl, kredi ve AKTS, öğrenme çıktıları, öğretim elemanı ve yardımcı bilgileri ile ders atamaları tek dosyayla alınıyor. Yükleme sonrası sistemle karşılaştırılıyor (yeni / değişen / aynı / kaynakta olmayan), bölüm başkanı onaylayınca uygulanıyor, eksik hesaplar açılıyor. Tekrar yüklemede yalnız değişenler güncelleniyor. Öğretim elemanı bilgisi kaynakta yoksa eşleştirmeyi bölüm başkanı ekrandan yapıyor. | Excel şablonuyla tamamlandı (gerekçe 5. bölümde). |
| 6 | Analizde iyi / orta / kötü kağıt yalnız birer örnekle sınırlıydı. | Öğretim elemanı her gruptan kaç öğrenci alınacağını seçiyor (1–10). Seçilen öğrencilerin puanı, soru soru verdiği cevap, doğru cevap ve doğru / yanlış / boş durumu raporda gösteriliyor. Resmi formun (TF-BM-SBA-01) "İOK Kağıt" sayfasına ve ayrı bir Excel dosyasına aktarılıyor. | Tamamlandı. |
| 7 | Proje, ödev, kısa sınav ve bonus katkılarının temel ağırlık dağılımını bozmaması gerekiyordu. | Ek not kalemleri ilgili sınavın (ara sınav ya da final grubu) içinde tanımlanıyor: **ağırlıklı kalem** (ör. sınav %70 + proje %20 + quiz %10, önce grup puanı hesaplanıyor, sonra dönem notuna Vize %40 / Final %60 oranında yansıyor) ve **ek puan** (bonus ya da ceza, ayrı sütunda). Ağırlık toplamı sistem tarafından denetleniyor (%100'ü aşamaz). Sonuç her zaman 0 ile maksimum puan arasına sınırlanıyor. Hangi kalemin hangi sınava ve hangi ağırlıkla dahil olduğu not tablosunda ayrı sütunlarla görünüyor. | Tamamlandı, hesaplar birim testleriyle doğrulandı. |
| 8 | İşlem kayıtları (log) yoktu. | Veri değiştiren her işlem, giriş ve çıkış kaydediliyor: kullanıcı, o anki rolü, işlem türü, ilgili ders / sınav, tarih, gerektiğinde önce / sonra değerleri. Görünürlük: Dekanlık tüm fakülte, bölüm başkanı kendi bölümü, öğretim elemanı kendisi ve yardımcıları. Yardımcının işlemleri kendi kimliğiyle kaydediliyor. Tarih, kullanıcı, işlem türü ve ders süzgeçleri, Excel indirme. | Tamamlandı. Yeni bir uç eklendiğinde kaydedilmemesini engelleyen otomatik test var. |
| 9 | Birden fazla kitapçıkta soru ve şık sırası farklı olunca analiz kitapçık sırasına göre yapılıyordu. | Kitapçıklar arası soru eşleştirmesi ve **şık eşlemesi**: elle girilebiliyor, soru kitapçıkları yüklendiyse metni birebir aynı olan sorular kesin eşleniyor, kalanlar için yapay zeka öneriyor. Son onay öğretim elemanında. Puanlama her kitapçığın kendi anahtarıyla, soru, şık ve öğrenme çıktısı analizleri A kitapçığı numaralarıyla tek soru olarak yapılıyor. | Tamamlandı. Örnek A / B kitapçıklarında 25/25 soru ve şık doğru eşlendi. |
| 10 | Sınavın tamamı için genel değerlendirme bölümü yoktu. | Analiz raporunda "Sınavın Değerlendirmesi" bölümü: genel başarı, zorlanılan sorular ve konular, başarılı ve eksik kalan öğrenme çıktıları, iyileştirme önerileri. Yapay zeka analiz sayılarından taslak üretiyor, öğretim elemanı düzenliyor ya da kendisi yazıyor. Kaydedilen metin resmi forma aktarılıyor. | Tamamlandı. |
| 11 | Raporlar oluşturulduğu anda bölüm başkanına açıktı. | Rapor durumları: **Taslak → Gönderildi → Revizyon İstendi**. Bölüm başkanı yalnız "Bölüme Gönder" ile gönderilmiş raporları görüyor, açıklamayla revizyon isteyebiliyor. Gönderildikten sonra sınav değişirse rapor kendiliğinden taslağa dönüyor. Durum geçmişi saklanıyor. | Tamamlandı. |
| 12 | (İsteğe bağlı) Bilgi İşlem Yöneticisi rolü. | Eklenmedi. Teknik yapılandırma (başlangıç hesapları, yapay zeka anahtarı, veritabanı bağlantısı) barındırma platformundaki ortam değişkenleriyle yapılıyor. | İsteğe bağlı olduğu için yapılmadı (5. bölüm). |

### 4.2. Proje incelemesindeki sözlü geri bildirimler

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| GANO'ya dayalı geçme durumu yönergeyle uyuşmuyordu. | GANO girişi, yüklemesi ve "Geçti (GANO) / Kaldı (GANO)" durumları kaldırıldı. DC alan öğrenci "Şartlı" olarak gösteriliyor. | Tamamlandı. |
| Sistemde demo kullanıcılar ve deneme verileri vardı. | Varsayılan kurulum temiz: yalnız Dekanlık ve bölüm başkanı hesapları ortam değişkenlerinden açılıyor. Demo verisi yalnız yerel test ortamında bir betikle kuruluyor. | Tamamlandı, canlı sistem temiz. |
| Sistem yalnız yerelde çalışıyordu. | Tek Docker imajı (API + arayüz), Render ve Neon için yapılandırma (`render.yaml`) ve adım adım README. | Canlıda (bağlantı 2. bölümde). |
| Kullanıcıların sistemi kendi başına öğrenmesi zordu. | Her sayfada "Bilgi" açıklaması, her rol için ilk girişte tanıtım turu ve dört rolün ekran görüntülü kullanım kılavuzu. | Tamamlandı. |

## 5. Tamamlanamayan işlevler ve gerekçeleri

| İşlev | Durum ve gerekçe |
|---|---|
| **Bologna gerçek servis entegrasyonu** | Bologna sisteminin programatik erişim biçimine (servis ya da dışa aktarım dosyası) ulaşamadık. Aynı verileri taşıyan Excel şablonuyla aktarım tamamlandı. Kaynak bir arayüzün (`IDersVeriKaynagi`) arkasında duruyor. Gerçek biçim gelince yalnız yeni bir kaynak sınıfı eklenecek, karşılaştırma, onay ve uygulama akışı değişmeden kullanılacak. |
| **Soru bankası** | Proje kapsamı ve süre nedeniyle yapılmadı. Yüklenen kitapçıkların soru metinleri sınav bazında saklanıyor, bu veri ileride bir soru bankasına temel olabilir. |
| **MÜDEK raporu** | Yapılmadı. Ders ve dönem düzeyindeki öğrenme çıktısı başarıları hesaplanıyor ve Excel'e aktarılıyor, ancak program çıktısı ilişkilendirmesi ve MÜDEK biçiminde rapor yok. |
| **Önceki dönemle karşılaştırma** | Yapılmadı. Dönemler arşivlenerek saklanıyor, ancak dönemler arası karşılaştırma ekranı yok. |
| **Karma sınav türü** (çoktan seçmeli + açık uçlu aynı sınavda) | Yapılmadı. Her sınav ya çoktan seçmeli ya açık uçlu olarak giriliyor. |
| **Word biçiminde rapor** | Raporlar Excel (resmi form TF-BM-SBA-01 ve dönem Excel'i) ve yazdırma / PDF olarak alınabiliyor. Word çıktısı yok. |
| **Bilgi İşlem Yöneticisi rolü** (isteğe bağlı) | Eklenmedi. Teknik ayarlar ortam değişkenleriyle yapılıyor (4.1, madde 12). |

Saygılarımızla,
[Ad Soyad]
[Ad Soyad]
