# SDS v2 – Hoca geri bildirimi sonrası değişiklikler

> Kaynaklar: hocanın "Proje Son Kontroller ve Teslim Gereksinimleri" belgesi, "Sınav Başarısı Analiz ve Değerlendirme Sistemi Yönergesi" ve sunumdaki sözlü geri bildirim.
> **Son teslim: 14 Aralık 2026 Pazartesi.** Bu dosya `docs/GEREKSINIMLER.md`'nin ÜZERİNE yazılan kurallardır; çelişki varsa bu dosya geçerlidir.
> Hesaplama kuralları (puanlama, yuvarlama, öğrenme çıktısı, dönem ortalaması, ek not kalemleri) DEĞİŞMİYOR; mevcut testler korunmalı.

## 0. Öncelik sırası

| Aşama | İçerik | Öncelik |
|---|---|---|
| 12 | Roller, bölüm, yardımcı öğretim elemanı, dekanlık, güvenli şifreler, işlem kayıtları, rapor gönderme, GANO'nun kaldırılması, iyi/orta/kötü kağıt seçimi | Kritik |
| 13 | Bölüm başkanının ders verisi aktarımı (Bologna) | Kritik (veri biçimi kullanıcıdan gelecek) |
| 14 | Yapay zeka (Gemini): soru kitapçığı ayrıştırma, kitapçık soru+şık eşleştirme, soru–çıktı önerisi, genel değerlendirme metni | Kritik |
| 15 | Rol turları, temiz kurulum, canlıya alma (Render + Neon), README | Kritik |
| 16 | Kullanıcı kılavuzları için ekran görüntüleri ve taslaklar, teslim e-postası taslağı | Kritik |

Kapsam dışı (teslim e-postasında gerekçesiyle "tamamlanamayan" olarak yazılacak): soru bankası, MÜDEK raporu, önceki dönemlerle karşılaştırma, karma sınav türü, Word biçiminde rapor.

## 1. Roller (4 rol)

Mevcut roller (Admin, Admin + Öğretim Üyesi, Öğretim Üyesi) kaldırılır, yerine:

| Rol | Kapsam | Yapabilecekleri |
|---|---|---|
| **Dekanlık** | Fakülte | Akademik dönem açar, kapatır, arşivler (arşivlenen dönem salt okunur). Bölüm tanımlar, bölüm başkanı atar. Harf notu şemaları, ağırlıklar, geçme eşiği, optik form şablonu. Tüm işlem kayıtları. Bölüm başkanlarına gönderilmiş raporları görür. Bölüm başkanlarının şifresini sıfırlar. |
| **Bölüm Başkanı** | Kendi bölümü | Ders verisini (Bologna) içe aktarır; dersleri, öğrenme çıktılarını, öğretim elemanı ve yardımcı hesaplarını bu veriden oluşturur; derslere öğretim elemanı atar. Bölüm kullanıcılarının şifresini sıfırlar. Bölümündeki işlem kayıtlarını görür. "Gönderildi" durumundaki raporları görür, revizyon isteyebilir. Başka bölümün hiçbir verisine erişemez. |
| **Öğretim Elemanı** | Sorumlu olduğu dersler | Sınav girişi, puanlama, öğrenme çıktıları, analiz, raporlar (mevcut işlevlerin hepsi). Dersine yardımcı öğretim elemanı atar veya yetkisini kaldırır. Raporu "Bölüm Başkanlığına Gönder". Kendi ve yardımcısının işlem kayıtlarını görür. |
| **Yardımcı Öğretim Elemanı** | Atandığı ders + dönem | O derste öğretim elemanıyla aynı sınav, puanlama, eşleştirme ve rapor işlemleri. Yardımcı atayamaz, raporu gönderemez, bölüm/fakülte ayarlarını göremez. |

- Bir kullanıcı birden fazla rol taşıyabilir (bölüm başkanı aynı zamanda öğretim elemanı olabilir). Arayüzde rol seçici ya da birleşik menü.
- Arayüzdeki rol etiketi "Dekanlık" (belgede böyle geçiyor).
- **Yetki sunucuda**: her uç noktada rol + bölüm + ders kapsamı denetlenir (`DersErisimHandler` sorumlu VEYA yardımcıyı kabul eder; yeni `BolumErisimHandler`). Sadece menüyü gizlemek yeterli değil; testler API'yi doğrudan çağırarak 403'ü doğrulamalı.
- Veri modeli: `Fakulte` (tek kayıt ama çok fakülteye uygun), `Bolum` (fakülteye bağlı, başkanı), `Ders.BolumId`, `DersYardimci(DersId, KullaniciId, AtayanId, Tarih)`.
- Mevcut demo/test hesapları yeni rollere taşınır (migration ya da seed güncellemesi).

## 2. Hesaplar ve şifreler

- İlk şifre ve sıfırlanan şifre **rastgele** üretilir (en az 12 karakter, harf+rakam+sembol). Kurala dayalı (e-posta + personel no) şifre KALDIRILIR.
- Geçici şifre yalnızca bir kez gösterilir; toplu hesap oluşturmada bölüm başkanı geçici şifre listesini tek seferlik Excel olarak indirebilir.
- İlk girişte ve sıfırlamadan sonra şifre değiştirme zorunlu (mevcut kural sürer).
- "Şifremi unuttum" talebi: öğretim elemanı/yardımcı → kendi bölüm başkanına; bölüm başkanı → Dekanlık.

## 3. İşlem kayıtları (log)

- `IslemKaydi`: kullanıcı, o anki rolü, işlem türü, ilgili ders/sınav/kayıt, tarih, gerekirse önce/sonra (JSON), kısa açıklama.
- Kaydedilecekler: giriş/çıkış, kullanıcı oluşturma, şifre sıfırlama, rol/yardımcı atama-kaldırma, ders aktarımı, sınav oluşturma/silme, adım tamamlama, cevap anahtarı onayı, not değişikliği, ek not, öğrenme çıktısı eşleştirme, rapor gönderme/revizyon, dönem açma/kapama, ayar değişiklikleri, yapay zeka çağrıları (model adı ile).
- Görünürlük: Dekanlık tümü; bölüm başkanı kendi bölümü; öğretim elemanı kendi + yardımcılarının. Yardımcının işlemleri kendi kimliğiyle kaydedilir.
- Ekran: tarih aralığı, kullanıcı, işlem türü, ders filtreleri; Excel indirme.

## 4. Raporların bölüm başkanlığına gönderilmesi

- Sınav analizi ve dönem değerlendirmesi için durum: **Taslak → Gönderildi → (Revizyon İstendi → Taslak) …**
- Öğretim elemanı "Bölüm Başkanlığına Gönder" der; bölüm başkanı yalnızca "Gönderildi" olanları görür, açıklamayla "Revizyon İste" diyebilir.
- Gönderildikten sonra değişen sınav otomatik "Taslak"a döner (ya da uyarı); durum geçmişi saklanır.

## 5. GANO'nun kaldırılması

- GANO girişi, yüklemesi, sütunları ve "Geçti (GANO) / Kaldı (GANO)" durumları kaldırılır.
- DC alan öğrenci yalnızca **"Şartlı"** olarak gösterilir. Diğer kurallar aynı (≥ 60 Geçti, FF Kaldı).
- Veritabanından GANO tablosu migration ile kaldırılır; raporlar ve Excel'ler güncellenir.

## 6. İyi / orta / kötü kağıtlar

- Öğretim elemanı her gruptan kaç öğrenci alınacağını seçer (varsayılan 1, en fazla 10).
- İyi = en yüksek n puan; Kötü = en düşük n; Orta = ortalamaya en yakın n (eşitlikte küçük öğrenci no).
- Her seçilen öğrenci için: öğrenci no, ad, puan, soru soru verdiği cevap, doğru cevap, doğru/yanlış/boş, soru puanı (açık uçluda soru puanları).
- Analiz ekranında bölüm olarak görünür; TF-BM-SBA-01'in "İOK Kağıt" sayfası ve ayrı bir Excel indirme bu seçime göre üretilir.

## 7. Bölüm başkanı veri aktarımı (Bologna) – Aşama 13

- Kullanıcı Bologna'dan alınabilecek verinin biçimini araştırıyor; biçim gelince aktarıcı ona göre yazılacak.
- Mimari şimdiden: `IDersVeriKaynagi` arayüzü; ilk uygulama **Excel şablonu** (sayfalar: Dersler [kod, ad, yarıyıl, dönem, tür, kredi, AKTS], ÖğrenmeÇıktıları [ders kodu, sıra, metin], Personel [ad soyad, e-posta, personel no, unvan, rol: Öğretim Elemanı/Yardımcı], DersAtamaları [ders kodu, e-posta, rol]).
- Akış: yükle → önizleme → **mevcutla karşılaştırma** (yeni / değişen / aynı / sistemde olup kaynakta olmayan) → bölüm başkanı onaylar → uygulanır. Hesabı olmayan kişiler için hesap açılır, geçici şifre listesi tek seferlik indirilir.
- Bologna'dan gelen öğrenme çıktıları sürümlenir; eski sınavların çıktı kopyaları (snapshot) değişmez. Elle ders ekleme de kalır (yalnız bölüm başkanı).

## 8. Yapay zeka (Google Gemini) – Aşama 14

Genel:
- `IYapayZekaServisi`'nin Gemini uygulaması. Anahtar yalnız ortam değişkeninde: `YapayZeka__ApiKey`, `YapayZeka__Model` (varsayılan güncel bir Gemini Flash modeli). Kodda, repoda, loglarda anahtar yok.
- Gemini'ye öğrenci adı/numarası GÖNDERİLMEZ; yalnız soru metinleri, çıktı metinleri ve toplu sayısal analiz.
- Her çağrı işlem kaydına model adıyla yazılır. Servis yoksa ya da hata verirse kullanıcıya açık mesaj; manuel yollar çalışmaya devam eder.
- Yapay zeka hiçbir şeyi kendiliğinden kesinleştirmez: her sonuç önizleme olarak gösterilir, öğretim elemanı düzenler ve onaylar.
- Testlerde gerçek API çağrılmaz; sahte (fake) servis ve kaydedilmiş örnek yanıtlar kullanılır.

a) **Soru kitapçığı yükleme ve cevap anahtarı**: Her kitapçık için PDF/DOCX yüklenir. Gemini soru numarası, soru metni, seçenekler, (kitapçıkta işaretliyse) doğru cevap ve puanı yapılandırılmış JSON olarak döndürür. Okunamayan kısımlar uydurulmaz, "okunamadı" diye işaretlenir. Önizleme tablosunda öğretim elemanı düzeltir ve onaylar; onaylanan cevaplar cevap anahtarına yazılır. Mevcut üç giriş yolu (optikten, şık şık, metin) aynen kalır; bu dördüncü yoldur. Anahtar onaylanmadan değerlendirme (adım 3'e geçiş) başlamaz.

b) **Kitapçıklar arası soru ve ŞIK eşleştirme**: Kitapçıklarda soru sırası VE şık sırası değişebilir. Model genişletilir: her B/C/D sorusu için A'daki karşılığı + şık eşlemesi (ör. B'deki A şıkkı = A kitapçığındaki C şıkkı). Yüklenen kitapçık metinlerinden Gemini önerir; elle de tanımlanabilir; öğretim elemanı onaylar. Puanlama her kitapçığın kendi anahtarıyla yapılır (değişmez); şık dağılımı ve soru analizleri A kitapçığı soru ve şık adlarına çevrilir.

c) **Soru–öğrenme çıktısı önerisi**: Soru metinleri + dersin çıktıları gönderilir; Gemini her soru için birincil (ve varsa ikincil) çıktı ve kısa gerekçe önerir. Matriste öneri olarak görünür; kabul et / düzenle / sil. Çıktı başarısı hesabı değişmez (birincil ve ikincil ikisi de ilişki sayılır).

d) **Genel değerlendirme metni**: Analiz sayılarından (genel başarı, düşük/yüksek başarılı sorular ve çıktılar, çok seçilen yanlış şıklar) sınavın genel değerlendirmesi ve iyileştirme önerileri üretilir; her öneri ilgili soru/çıktı ve oranla gerekçelendirilir. Öğretim elemanı düzenler veya kendisi yazar; kaydedilir; analiz ekranında ve TF-BM-SBA-01 "Sınavın Değerlendirmesi" alanında görünür. "Yakında" kartının yerini alır.

## 9. Rol turları – Aşama 15

- Her rol için adım adım tanıtım turu (ör. driver.js): ilk girişte bir kez otomatik, sonra kullanıcı menüsünden "Turu Başlat".
- Tur metinleri bilgi kutusu metinleriyle aynı yazım kurallarına uyar (`bilgiMetinleri.ts` kuralları), tek dosyada.

## 10. Teslim ortamı – Aşama 15

- **Temiz kurulum**: canlı sistemde demo kullanıcı, deneme dersi, örnek öğrenci verisi YOK. Yalnız başlangıç hesapları: 1 Dekanlık, 1 Bölüm Başkanı (Bilgisayar Mühendisliği); şifreleri ortam değişkeninden, ilk girişte değiştirme zorunlu. Demo verisi yalnız yerel/test ortamında, betikle.
- **Canlıya alma**: Render (tek Docker web servisi: API + derlenmiş arayüz aynı imajda, ASP.NET statik dosyaları sunar) + Neon (PostgreSQL). `render.yaml`, gerekli ortam değişkenleri listesi, README'de adım adım. Sağlık ucu ve migration açılışta.
- README: proje, teknolojiler, kurulum (yerel/Docker/canlı), ortam değişkenleri, roller, yapay zeka yapılandırması, docs/ listesi.

## 11. Kılavuz ve teslim – Aşama 16

- Playwright ile her rolün ana ekranlarının ekran görüntüleri (`docs/kilavuz/ekranlar/`), demo verisiyle yerel ortamda.
- Her rol için kılavuz taslağı (Markdown → Word): giriş, ekranlar, butonların görevleri, işlem sırası, dikkat edilecekler, olası hata mesajları.
- Teslim e-postası taslağı: "Tespit edilen eksiklik – Yapılan düzeltme – Son durum" tablosu + tamamlanamayanlar.
