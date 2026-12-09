# SDS – Sınav Değerlendirme Sistemi: Gereksinim Dokümanı

> Kaynak: Hocanın verdiği sunum (SDS-sunum_1) + mevcut sistemin 5,5 dk'lık ekran kaydı + öğrencinin cevapları.
> Bu doküman projenin "tek doğru kaynağı"dır. Bir kural değişirse önce burası güncellenir, sonra kod.
> `[AÇIK]` ile işaretli maddeler henüz netleşmedi; varsayılan davranış yanında yazılı, ayarlanabilir yapılmalı.

---

## 1. Amaç ve kapsam

Selçuk Üniversitesi Teknoloji Fakültesi'nde şu an kullanılan sınav değerlendirme sistemi **sıfırdan yeniden yazılacak**.
Öğretim üyesi yalnızca optik okuyucu dosyasını (.txt) ve sınıf listesini (.xlsx) yükler; eşleştirme, puanlama, harf notu,
öğrenme çıktısı analizi ve resmi raporlar sistemde adım adım üretilir.

- Hedef ortam: geliştiricinin kendi bilgisayarında çalışan demo (Docker Compose ile tek komut).
- Sistem **arşivli, yıllarca kullanılan** bir sistem gibi tasarlanır: geçmiş akademik yıl/dönem verileri saklanır ve görüntülenebilir.
- **Yapay zeka modülü**: API'yi okul daha sonra verecek. Şimdilik yalnızca arayüzü (interface) ve "Yakında" yer tutucusu yapılır.

## 2. Teknoloji yığını (sunumdaki ile aynı)

| Katman | Teknoloji |
|---|---|
| Sunucu | ASP.NET Core 8 Web API (C#), Entity Framework Core, PostgreSQL, JWT |
| Arayüz | React + TypeScript, Vite, Tailwind CSS, TanStack Query, React Router |
| Excel | ClosedXML (okuma + yazma) |
| Grafik | Recharts |
| Dağıtım | Docker + Docker Compose (+ Nginx), GitHub Actions (CI) |
| Test | xUnit (backend), Vitest (frontend, kritik yardımcılar için) |

Not: .NET 8'in resmi desteği Kasım 2026'da bitiyor. Demo için sorun değil; sunumla birebir aynı olsun diye 8 kullanılır.
Geçiş gerekirse .NET 10 LTS'ye yükseltmek tek satırlık hedef çerçeve değişikliğidir.

## 3. Roller ve yetkiler

| Rol | Yetki |
|---|---|
| **Admin** | Sistemi yönetir. Öğretim üyesi ekler, yönetici yetkisi verir/alır. Kendi dersi yoktur. |
| **Admin + Öğretim Üyesi** | Kendi derslerine ek olarak yönetim paneline erişir: şifre sıfırlama, kullanıcı işlemleri, notlandırma kuralları, optik form ayarları. |
| **Öğretim Üyesi** | Yalnızca eğitmen olarak tanımlı olduğu derslerde sınav girer, not düzenler, rapor görür. |

- Ders erişim kontrolü **backend'de tek bir yerde** (policy/handler) yapılır ve her sınav/not uç noktasında uygulanır.

## 4. Kimlik doğrulama

- E-posta + şifre ile giriş, JWT (access token; demo için refresh token opsiyonel).
- Admin kullanıcı eklerken varsayılan şifre atanır. **İlk girişte ya da şifre sıfırlandıktan sonra** kullanıcı şifresini değiştirmeden sisteme giremez (`MustChangePassword` bayrağı).
- **Şifremi unuttum** → talep oluşur (Bekleyen). Yönetici onaylar ya da reddeder (Bekleyen / Onaylanan / Reddedilen sekmeleri).
  Onaylanınca şifre şu kurala döner: `e-postanın @ öncesi + personel numarası + *` (örn. ali@selcuk.edu.tr, 12345 → `ali12345*`). `MustChangePassword = true`.
- Rolüne göre yönlendirme: admin → yönetim paneli, öğretim üyesi → ders panosu.
- Şifreler hash'lenerek saklanır (ASP.NET Identity PasswordHasher veya BCrypt).

## 5. Akademik yıl, dönem ve arşiv

- Her ders bir **akademik yıl** (örn. 2026-2027) ve **dönem** (Güz / Bahar) ile ilişkilidir.
- Ders panosunda üstte akademik yıl seçici vardır; geçmiş yıllar seçilip eski sınavlar ve raporlar görüntülenebilir.
- **Kural anlık görüntüsü (snapshot):** Bir sınav/dönem değerlendirmesi hesaplandığında kullanılan harf notu şeması ve ağırlıklar o kayda kopyalanır.
  Admin sonradan kuralları değiştirse bile eski raporlar değişmez.

## 6. Ders panosu ve ders sayfası

- Öğretim üyesi seçili yıla ait derslerini kart olarak görür (ders kodu + ad).
- "Yeni Ders Ekle": ders kodu ve ad girilerek ders oluşturulur; oluşturan kişi eğitmen olur.
- Ders sayfasında 4 kart: **Vize, Final, Bütünleme, Dönem Değerlendirme**.
  - Vize/Final/Bütünleme kartının menüsü: *Yeni Sınav Girişi*, *Sınavı Düzenle*, *Analiz*.
  - Yeni sınav girişinde önce tür sorulur: **Çoktan Seçmeli** veya **Açık Uçlu**.
  - **Dönem Değerlendirme**, en az iki sınav (vize + final ya da vize + bütünleme) girilmeden açılmaz (devre dışı görünür).
- Her ders + sınav türü için tek aktif sınav kaydı olur. Silinebilir ("Sınavı Sil", onaylı).

## 7. Çoktan seçmeli sınav girişi (5 adımlı sihirbaz)

Üstte adım göstergesi bulunur. Bir adım tamamlanmadan sonrakine geçilmez. Her adımda "Sıfırla" vardır.
Sihirbazın durumu sunucuda taslak olarak saklanır; sayfa yenilense de kaybolmaz.

### 7.1 Adım 1 – Dosya yükleme
- **Optik dosyası (.txt)**: tek dosya. **Sınıf listesi (.xlsx)**: 1 veya 2 dosya (iki şube), sayaç "1/2" biçiminde.
- İkisi de yüklenmeden "İleri" pasiftir.
- Uyarı kutusu: "Sistem yöneticisi tarafından girilmiş güncel optik format kullanılmaktadır."
- "Sınıf Listesi Formatı Nasıl Olmalı?" açılır yardım kutusu.
- Yüklemede dosyalar ayrıştırılır. Hatalar satır numarasıyla gösterilir.
  Hatalı satırı olan dosya **kabul edilir** (karar verildi): okunamayan satırlar listelenir, o öğrenciler optikte yokmuş gibi olur. Hiç kayıt okunamazsa dosya alınmaz.
  Okunamayan satırlar eşleştirme adımında da gösterilir; satırdan okunabilen numara sınıf listesinde eşleşmemiş bir öğrenciye aitse o öğrenci "N. satır hatalı" diye işaretlenir.
- Optikteki **sınav türü alanı** girilen sınavla uyuşmuyorsa (örn. final girişinde vize işaretli kayıtlar) uyarı verilir, engellenmez (karar verildi).
  `[AÇIK]` Alanın kodları netleşmedi; varsayılan 1 = Vize, 2 = Final, 3 = Bütünleme (`SistemAyari`: `OptikSinavTuruKodlari`).
- **Numarası boş optik kayıtları** tespit edilir ve geçici numara verilir (bildirim: "2 adet numarası boş kayıt tespit edildi ve otomatik olarak tanımlandı"). Bunlar eşleştirme adımında elle eşleştirilir.

#### Optik .txt formatı
Sabit genişlikli satırlar. Gerçek düzen (hocanın verdiği örnek dosyadan, karar verildi): `ÖĞRENCİ NO | boşluk | SINAV TÜRÜ | boşluk | KİTAPÇIK | AD SOYAD | CEVAPLAR`, örn.:
```
233301014         1 AAHMET YILMAZ         AAEEEABCDD...
```
(0–8 `233301014`, 9–17 boşluk, 18 sınav türü `1`, 19 boşluk, 20 kitapçık `A`, 21–41 `AHMET YILMAZ` + boşluklar (21 karakter), 42'den itibaren cevaplar `AAEEEABCDD...`.)
- Gerçek dosya UTF-8 (BOM yok), CRLF; satırlar cevap alanının sonuna kadar (100 soruluk yer, ~142 karakter) boşlukla doldurulur, son satırda satır sonu olmayabilir.
  **Satır sonundaki boşluklar soru sayılmaz**: soru sayısı önerisi boşlukları kırpılmış en uzun cevaptan gelir; anahtar satırı varsa yalnızca anahtar satırlarından.
- Alanların yeri **kodda sabit değildir**; admin'in "Optik Form Ayarları"ndan okunur (0 tabanlı, bitiş dahil):
  öğrenci no, ad soyad, kitapçık türü, sınav türü (opsiyonel), cevapların başlangıç indisi (ve opsiyonel bitiş).
- Varsayılan ayar (değiştirilebilir, karar verildi): no 0–8, sınav türü 18–18, kitapçık 20–20, ad 21–41, cevaplar 42'den satır sonuna.
  Veritabanında hâlâ eski varsayılan (no 0–8, tür 9, ad 10–30, kitapçık 31, cevaplar 32+) duruyorsa açılışta yenisiyle değiştirilir; sınavların snapshot'ı değişmez.
- **Okunamayan hane**: numara alanında boşluk/`*`/`-` olabilir (örn. `2433120 5`). Öğrenci numarası her zaman 9 hanedir; numara alanı **kırpılmaz**,
  baştaki ve sondaki boşluk da okunamayan hanedir (alan tamamen boşsa `BOS-xx`). Satır hatalı sayılmaz, uyarı verilir; eşleştirmede okunamayan hane
  joker sayılarak aynı uzunlukta, diğer haneleri aynı tek numara önerilir (karar verildi).
- **Karakter kodlaması** otomatik algılanır: UTF-8 (BOM'lu/BOM'suz) ve Windows-1254 (Türkçe). Ç, Ğ, İ, Ö, Ş, Ü doğru okunmalı.
- Cevap karakterleri: A–E geçerli. Boşluk, `*` ve diğer karakterler boş/geçersiz sayılır (puan 0). Küçük harf büyüğe çevrilir.
- **Cevap anahtarı satırı**: Hocalar cevap anahtarını da bu dosyaya satır olarak koyar. Gerçek dosyada anahtar satırlarının numarası `000000000`,
  kitapçık alanı A/B, ad ve sınav türü boştur. **Numarası `000000000` olan satırlar hiçbir zaman öğrenci sayılmaz** (karar verildi, önceki "otomatik tanıma yok" kararının yerine).
  Adım 2'de her kitapçık için kitapçık alanı o harf olan anahtar satırı "Optikten seç" ile **otomatik ön seçili** gelir; hoca başka satır seçebilir ya da elle girebilir.
  Tüm satırlar "Optikten seç" listesinde gösterilir; seçilen satır anahtar olur ve öğrenci listesinden çıkarılır.
- Ayrıştırıcı `IOptikParser` arayüzü arkasındadır; format değişirse yalnızca ayar veya bu sınıf değişir.

#### Sınıf listesi .xlsx (OBİS çıktısı)
- En azından öğrenci no ve ad soyad sütunları. Başlık satırı otomatik bulunur (ilk 15 satırda "No"/"Numara" ve "Ad"/"Adı Soyadı" içeren satır).
- Ad ve soyad ayrı sütunlardaysa birleştirilir. Boş satırlar atlanır. Numaralar metin olarak tutulur (baştaki sıfırlar korunur).
- Hem .xlsx hem eski .xls (Excel 97-2003) okunur (sınıf listesi, puan listesi, ek not ve GANO dosyaları).
- Aynı numara iki kez geçerse: ad da aynıysa tek kayıt sayılır ve uyarı verilir; ad farklıysa çakışan satır numaralarıyla hata verilir ve o numaralı kayıtlar alınmaz (karar verildi).
  Puan listelerinde ad aynı ama değer farklıysa da hata verilir.
- Gerçek sınıf listesi (hocanın verdiği örnek): 1. satırda `OGRENCINO`, `ADSOYAD`, `SINAVNOTU` (boş) başlıkları; numaralar sayı hücresi.
  Sayı hücresindeki numara metne `.0` ve bilimsel gösterim olmadan, haneleri korunarak çevrilir.

- **Sınav Tarihi (karar verildi, son düzenlemeler)**: 1. adımda isteğe bağlı alan (iki sınav türünde de). Hesaplara girmez; bu yüzden tamamlanmış
  sınavda da düzenlenebilir ve sınavı düzenlemeye açmaz. 2000–2099 dışı reddedilir. TF-BM-SBA-01, analiz raporu (ekran + Excel) ve dönem Excel'inde gösterilir.

### 7.2 Adım 2 – Cevap anahtarı
- Üst satır: **Maksimum Puan** (varsayılan 100), **Kitapçık Sayısı** (1 = A, 2 = A,B, ... en fazla 4), **Puanları Dinamik Dağıt** (açık: max/soru sayısı eşit dağıtılır; kapalı: her sorunun puanı elle girilir ve toplam max'a eşit olmalı), **Birden fazla şıkkı doğru kabul et**.
- Soru sayısı, optik cevap alanının uzunluğundan önerilir; değiştirilebilir.
- Her kitapçık için ayrı panel ve **üç giriş yolu** (hepsi aynı veriyi düzenler, biri değişince diğerleri güncellenir):
  1. **Optikten seç**: optik dosyasının satırlarından biri seçilir ve onun cevapları anahtar olur.
  2. **Şık şık işaretleme**: her soru için A–E butonları. Çoklu doğru açıksa birden fazla şık seçilebilir. Soru başına puan alanı.
  3. **Metin olarak yapıştırma**: `ABCDEEDCDE...` gibi tek satır. Uzunluk soru sayısıyla eşleşmezse uyarı verilir.
     Çoklu doğru için soru içinde köşeli parantez: `AB[CD]E` (3. soru C veya D). Boş geçilecek soru için `-`.
- **İptal edilen soru**: birden fazla şıkkı (veya tüm şıkları) doğru kabul ederek ifade edilir.
- Her kitapçık panelinin altında "Düzenle" ile tekrar açılabilir.
- **Kitapçığı boş ya da tanımsız kayıt** (karar verildi): sınav tek kitapçıklıysa her kayıt A sayılır. Birden fazla kitapçık varsa bu kayıtlar adım 2'de uyarıyla bildirilir,
  eşleştirme adımında hoca her biri için kitapçığı seçer; eşleşen bir kaydın kitapçığı seçilmeden adım 3 tamamlanmaz.

### 7.3 Adım 3 – Veri eşleştirme
- Sınıf listesindeki her öğrenci, optik kaydıyla öğrenci numarasından eşleştirilir.
- **Tam eşleşme** yoksa **benzer numara** önerilir: aynı uzunlukta ve tek hanesi farklı (örn. `003311079` ↔ `203311079`), özellikle baştaki hane farkı. Öneri kullanıcı onayı ister.
- Optik numarasında **okunamayan hane** varsa (boşluk, `*`, `-`; örn. `2433120 5`) o hane joker sayılır: aynı uzunlukta, okunan haneleri aynı **tek** liste numarası
  "Okunamayan hane" önerisi olarak gösterilir (iki yönde de tek olmalı) ve onay ister. Bu öneriyi alan kayıt ad önerisine girmez.
- **Ad soyad önerisi** (karar verildi): numarası boş (`BOS-xx`) ya da hiçbir numarayla tutmayan optik kayıtları için ad soyad benzerliğine göre de öneri yapılır.
  Türkçe harf, büyük/küçük harf ve boşluk farkı yok sayılır. Güçlü benzerlik: adlar aynı; ya da optikteki ad (en az iki kelime) alan kısa olduğu için kesilmiş ve listedeki adın başı;
  ya da en az 8 karakterlik adlarda tek harf farkı. Yalnızca tek güçlü aday varsa (iki yönde de) önerilir ve onay ister. Benzer numara önerisi olan kayıt ad önerisine girmez.
- İki liste yan yana: "Optik Verisi (N eşleşmemiş)" ve "Sınıf Listesi (N eşleşmemiş)". Arama kutuları, çoklu seçim, **Seçili Kayıtları Eşleştir**, **Göz ardı et** (tekil ve toplu).
- **Bekleyen Eşleştirmeler** paneli: yapılan eşleştirmeler listelenir, "Geri Al" ile çözülebilir, "İleri"de kaydedilir.
- Herkes eşleştiyse büyük onay ekranı: "Optik verilerinize göre sınava herkes katılmış ve bilgilerini doğru girmiş".
- "Renk Kodları" açıklaması (eşleşti / öneri / eşleşmedi / göz ardı).
- Sınıf listesinde olup optikte olmayan öğrenci **sınava girmemiş** sayılır: puanı `-1` olarak saklanır ve istatistiklere katılmaz ("Toplam / Giren" ayrımı).

### 7.4 Adım 4 – Not düzenleme
- Tablo sütunları: seçim kutusu, Öğrenci No, Ad Soyad, **Ham Puan**, **Eklemeler**, **Düzeltilmiş Puan**, **Harf Notu**. Sıralanabilir, aranabilir.
  Harf notu düzeltilmiş puana uygulanır (karar verildi): taslak sınavda yönetmeliğin güncel şeması, tamamlanmış sınavda sınava kopyalanan şema kullanılır. Girmeyen öğrencinin harfi yoktur ("–"). Excel'e de sütun olarak çıkar.
- Ham puan = Σ (doğru cevaplanan sorunun puanı). Kitapçığa göre doğru anahtar kullanılır.
- Ham ya da düzeltilmiş puan elle değiştirilebilir (itiraz vb.). Değişiklik kaydı tutulur (kim, ne zaman, eski/yeni).
- **Ek not kalemleri** (karar verildi): Hoca bir sınava istediği kadar **ayrı adlı kalem** ekleyebilir (Proje, Sunum, Ödev, Bonus veya kendi verdiği ad). Her kalem tabloda **ayrı sütun** olarak görünür, her öğrenciye farklı değer girilebilir.
  Her kalemin iki türü olabilir:
  - **Ek puan**: değer doğrudan puana eklenir (örn. Bonus +5, Sunum +10).
  - **Ağırlıklı not**: 0–100 arası bir not ve bir ağırlık (örn. Proje %30). O zaman düzeltilmiş puan = sınav puanı × (100 − Σ ağırlık)% + Σ (kalem notu × ağırlık%). Ağırlıklar toplamı %100'ü geçemez.
  Değerler üç yoldan girilir: tablodan tek tek, "herkese aynı değer" (seçili öğrencilere toplu) ve **Excel'den yükleme** (`OGRENCINO`, `ADSOYAD`, `SINAVNOTU`; numaraya göre eşleşir, eşleşmeyen satırlar raporlanır). Pencerede örnek tablo ve kurallar gösterilir.
  Kalemlerin her biri ve kim tarafından ne zaman girildiği saklanır; raporlarda ve Excel çıktısında ayrı sütun olarak çıkar.
- Düzeltilmiş puan = önce ağırlıklı kalemler uygulanır, sonra ek puanlar eklenir; sonuç [0, Maks] aralığına kırpılır. Elle düzeltme en son uygulanır ve önceliklidir.
- **Kalem değerleri ve uyarılar (karar verildi)**:
  - Ek puan değeri **−Maks ile +Maks** arasındadır; negatif değer ceza olarak kullanılabilir (örn. −5). Sonuç her zaman [0, Maks] aralığına kırpılır.
  - Ağırlıklı not değeri 0–100; kalem ağırlığı %0'dan büyük, en fazla %100. Değer girilmemiş ağırlıklı kalem 0, ek puan kalemi 0 sayılır.
  - Kalem adı boş olamaz, en fazla 40 karakter; aynı sınavda aynı ad (Türkçe harf ve büyük/küçük harf farkı yok sayılarak) iki kez kullanılamaz.
  - Ağırlıkların toplamı **%100** olursa sınav puanının ağırlığı 0 kalır; kaydetmeden önce uyarı gösterilir ("Sınav puanı nota hiç katılmayacak, emin misiniz?").
  - Excel'den yüklemede hoca değerlerin yazılacağı kalemi seçer: **mevcut bir kalem** ya da **yeni kalem** (ad, tür, ağırlık).
- **Sınava girmeyen öğrenci (karar verildi)**: kalem değerleri saklanır ama uygulanmaz; öğrenci "Girmedi" (−1) kalır ve istatistiklere katılmaz.
- **"Girmedi" görünen öğrenciye elle puan (karar verildi)**: optik kağıdı okunamadı ya da kaybolduysa hoca bu öğrenciye elle ham ya da düzeltilmiş puan girebilir.
  **Açıklama zorunludur.** Öğrenci sınava **girmiş sayılır** ("Girdi (elle)"), saklı kalem değerleri uygulanır, istatistiklere katılır; kayıt elle düzeltme
  geçmişine açıklamasıyla yazılır. Puan kaldırılınca yeniden "Girmedi" olur. Öğrenci girmişken yapılmış bir düzeltme, öğrenci sonradan (eşleşme çözülünce)
  girmedi olursa uygulanmaz, saklanır (o düzeltme başka birinin optik kaydının puanına aitti). Kağıt sonradan bulunup eşleşirse elle puan geçerli kalır ve
  "hesaplanan puan değişti" diye işaretlenir. Optik cevabı olmadığından bu öğrenci soru bazlı analizlere katılmaz.
- **Yuvarlama sırası (karar verildi)**: ham puan `PuanYuvarlama` ile tam sayıya yuvarlanır ve tabloda öyle görünür; düzeltilmiş puan bu yuvarlanmış ham puandan
  hesaplanır (hoca elle doğrulayabilsin) ve sonuç bir kez daha tam sayıya yuvarlanır. Elle girilen puanlar da tam sayı olarak saklanır.
- **Elle düzeltme**: ham puan ya da düzeltilmiş puan için ayrı ayrı yapılır, kaldırılabilir; her değişiklik geçmişe yazılır (kim, ne zaman, alan, eski/yeni, açıklama).
  Elle ham puan girilmişse kalemler bu puana uygulanır; elle düzeltilmiş puan girilmişse doğrudan o kullanılır. Elle puanlar tam sayıdır;
  değeri girilmemiş kalem 0 sayılır; eşleştirmede göz ardı edilen kayıtlar not tablosunda gösterilmez (karar verildi).
- **Eşleştirme adımı yeniden kaydedilince korunan veriler (karar verildi)**: ek not kalemleri, değerleri ve elle düzeltmeler öğrenci numarasına bağlı tutulur.
  3. adım (ya da 1–2. adım) değişip yeniden kaydedilse de silinmez, aynı numaralı öğrenciye yeniden uygulanır; yalnızca 4. adımın onayı düşer.
  Listeden çıkan öğrencinin değerleri saklanır ve 4. adımda "listede olmayan öğrenci" uyarısıyla bildirilir. Elle düzeltilmiş öğrencinin hesaplanan puanı sonradan
  değişirse tabloda belirtilir.
- **Özet istatistikler** (canlı): Toplam / Giren, Ortalama, Medyan, Std. Sapma, En Yüksek, En Düşük. Yalnızca sınava girenlerin düzeltilmiş puanı katılır.
  **Standart sapma örneklem standart sapmasıdır** (n−1; Excel'deki STDSAPMA / STDEV.S ile aynı sonuç, karar verildi). Tek öğrenci girdiyse 0.
- **Excel'e Aktar** (bu tablo): her kalem ayrı sütun, elle düzeltilenler işaretli, altta özet istatistikler.

### 7.5 Adım 5 – Öğrenme çıktıları
- **Kitapçık Soru Eşleştirme (zorunlu, birden fazla kitapçık varsa)**: B (C, D) kitapçığındaki her sorunun A kitapçığındaki karşılığı seçilir (açılır listeden; seçilen numara diğer hücrelerde tekrar seçilemez). "Tüm hücreleri doldurun" uyarısı, sıfırla, **Kaydet**. Kaydedilmeden çıktı girişi açılmaz.
  Analizler her zaman **A kitapçığı soru numarasına** göre yapılır.
- **Yeni Öğrenme Çıktısı Ekle**: açıklama metni + "Öğrenme Çıktısı Ekle".
- **Öğrenme Çıktılarını Getir**: aynı ders kodunun daha önce (önceki sınav veya yıllarda) sistemde tanımlanmış çıktıları getirilir.
  (Bologna sistemine gerçek bağlantı yok; ileride eklenebilsin diye `IOgrenmeCiktisiKaynagi` arayüzü kullanılır.)
- **Öğrenme Çıktıları – Soru İlişkilendirmesi** matrisi: satırlar çıktılar, sütunlar soru numaraları, onay kutuları. Çıktı silinebilir.
- En az bir çıktı yoksa "Analiz için en az bir öğrenme çıktısı eklemelisiniz" uyarısı.
- **Kaydet ve Analizi Gör** → sınav tamamlanır, analiz raporu açılır.
- **Tamamlanmış sınavı düzenleme (karar verildi)**: "Sınavı Düzenle" sihirbazı salt okunur açar. "Düzenlemeye Aç" (onaylı) sınavı tüm verileriyle
  taslağa döndürür; analiz raporu yeniden "Kaydet ve Analizi Gör" denene kadar kapalıdır. Yeniden tamamlanınca o anki analiz eşikleri yeniden kopyalanır.
- **Çıktı kimliği (karar verildi)**: çıktının kimliği metinden bağımsız ve kalıcıdır (ders kodu düzeyinde katalog). Metin düzeltilse de kimlik değişmez.
  Her sınav, kullandığı metnin o anki halini kendi kaydına snapshot olarak yazar; eski sınavların raporu bu snapshot'ı gösterir. "Getir" ve "Önceki sınavdan
  kopyala" ile gelen çıktı aynı kimliği kullanır; yeni eklenen çıktı yeni kimlik alır. Otomatik birleştirme yoktur. Dönem düzeyinde birleştirme kimliğe göre yapılır.
- **Mevcut çıktı önerisi (karar verildi)**: hoca yeni çıktı yazarken dersin mevcut çıktılarından benzerini önerme şimdilik yok; yapay zeka servisi
  gelince `IYapayZekaServisi` üzerinden eklenecek (§12). Aynı sınavın listesinde aynı metin (harf/boşluk/noktalama farkı yok sayılarak) yine engellenir.
- Kitapçık sayısı değişirse kitapçık eşleştirmesi, soru sayısı değişirse eşleştirme ve matris silinir (çıktılar korunur).

### 7.6 Öğrenme çıktısı – soru ilişkilendirme kuralları (kritik bölüm)
Bu bölüm akreditasyon (AMÜDEK) belgeleri için kullanılır. Mevcut sistemde hatalı çalışıyor; yeni sistemde doğru ve açıkça tanımlı olmalı.

**Mevcut sistemde gözlenen sorunlar (tekrarlanmayacak):**
- Çoktan seçmeli vizede çıktının "başarı oranı" Excel'de %2,78 çıkmış. Bu değer, sınavın genel başarı oranıyla (%2,8) aynı. Yani çıktıya özgü bir hesap yapılmıyor.
- Açık uçlu finalde çıktının başarı oranı %0 görünüyor, çünkü soru bazlı puan olmadan hesaplanamıyor.

**Matris arayüzü:**
- Satırlar çıktılar (ÖÇ1, ÖÇ2, ...), sütunlar **A kitapçığına göre** soru numaraları. 25+ soruda yatay kaydırma olur. Çıktı adı sütunu ve başlık satırı sabit kalır.
- Hızlı işaretleme: satıra tıklayıp sürükleyerek aralık seçme, "satırı temizle", "tüm sorular" düğmesi. Bir soru **birden fazla çıktıya** bağlanabilir.
- Her sütunun altında, soru hiçbir çıktıya bağlı değilse uyarı ikonu. Her satırın sonunda bağlı soru sayısı ve toplam puan.
- Uyarılar (kaydetmeyi engellemez): "3 soru hiçbir çıktıya bağlı değil", "ÖÇ4'e hiç soru bağlanmadı".
- Çıktı metni düzenlenebilir, sıralanabilir, silinebilir. Silinen çıktının eşleşmeleri de silinir (onay ister).
- **Önceki sınavdan kopyala**: aynı dersin (bu yıl veya geçmiş yıllar) başka bir sınavındaki eşleştirmeyi, soru sayısı uyuyorsa tek tıkla getirir.

**Hesap tanımları** (Domain'de saf fonksiyon, birim testli):
- Çıktının soru kümesi S, her sorunun puanı p(s), öğrencinin o sorudan aldığı puan a(i,s).
- **Öğrenci çıktı başarısı** = Σ a(i,s) / Σ p(s) × 100 (s ∈ S).
- **Çıktı başarı oranı (sınıf)** = sınava girenlerin öğrenci çıktı başarılarının ortalaması (%).
- **Çıktıya ulaşan öğrenci oranı** = öğrenci çıktı başarısı ≥ eşik (varsayılan %50, ayar) olan öğrencilerin yüzdesi.
- Çoktan seçmelide a(i,s) = doğruysa p(s), değilse 0. Boş cevap, iptal edilen (tüm şıkları doğru) soruda da puan almaz (ham puanla aynı kural).
- **p(s) öğrencinin kendi kitapçığından alınır (karar verildi)**: B kitapçıklı öğrencinin j. sorusu A'daki karşılığının (s) yerine sayılır, puanı B anahtarındaki puandır.
  Eşlenen sorular arasında puan farkı varsa eşleştirme kaydedilirken uyarı verilir, kayıt engellenmez.
- Soru bağlanmamış çıktının başarısı **hesaplanamaz** (boş gösterilir, %0 değil). Değerler yuvarlanmadan hesaplanır, ekranda tek ondalıkla gösterilir.
- **Kimler katılır (karar verildi)**: çıktı, soru ve şık analizine optik cevabı olan öğrenciler katılır. "Girmedi" görünüp elle puan girilen öğrenci (optik cevabı yok)
  kartlara, başarı oranına ve puan dağılımına katılır, soru bazlı analizlere katılmaz; raporda sayısı ayrıca yazılır.
- Eşikler (çıktı eşiği %50, geçme eşiği 60) `SistemAyari` → `AnalizKurallari`'ndadır ve sınav tamamlanırken sınava snapshot olarak yazılır.
- Raporlarda iki değer birlikte gösterilir: "ÖÇ2: ortalama %64 · ulaşan öğrenci %71".
- **Dönem düzeyi**: Aynı çıktı (aynı ders kodu ve metin, ID ile) vize, final ve bütünlemede kullanıldıysa sınav ağırlıklarıyla birleştirilmiş başarı da gösterilir (dönem raporu ve dönem Excel'inin "Öğrenme Çıktıları" sayfası).

**Açık uçlu sınavlarda soru bazlı puan:**
- Çıktı analizi için soru başına puan gerekir. Hocanın yüklediği listede `S1..Sn` (veya `1..n`) sütunları varsa sistem bunları okur. Toplam = soru puanları toplamı; dosyadaki toplamla uyuşmazsa uyarı verilir.
- Sistem, sınıf listesinden **doldurulacak şablon Excel** üretir: `OGRENCINO`, `ADSOYAD`, `S1..Sn`, `SINAVNOTU` (karar verildi; sınıf listesindeki öğrencilerle dolu). Hoca bunu indirip doldurur.
- Yalnızca toplam puan verilirse çıktı analizi yapılamaz. Arayüz bunu açıkça söyler ("Soru bazlı puan olmadığı için öğrenme çıktısı başarısı hesaplanamadı"); %0 gösterilmez.

## 8. Açık uçlu sınav girişi (5 adımlı sihirbaz)

1. **Sınıf Listesi**: hocanın hazırladığı Excel, sınıf listesiyle aynı biçim (karar verildi): `OGRENCINO`, `ADSOYAD`, `SINAVNOTU` (+ varsa `S1..Sn`); 1–2 şube.
   Gerçek OBİS listesinde `SINAVNOTU` boştur; o zaman puanlar 3. adımda girilir. Uyarı: "Lütfen OBİS sisteminden temin ettiğiniz orijinal sınıf listesi dosyasını yükleyin. Dosyada öğrenci bilgileri eksiksiz bulunmalıdır."
2. **Soru Sayısı**: soru sayısı + maksimum puan. Bilgi: "10 soru, maksimum 100 puan olarak tanımlandı". Listede S sütunları varsa soru sayısı onlardan önerilir.
   Soru tam puanları varsayılan olarak eşit dağıtılır; istenirse her soru için elle girilir (toplamı maksimum puana eşit, her biri > 0).
3. **Not Yükleme**: 1. adımdaki dosyadaki puanlar otomatik alınır. Puan yoksa üç yol (karar verildi): **doldurulmuş şablonu yükleme**, **ayrı bir puan dosyası yükleme**, **tabloda elle girme**.
   - Puan sütunu algılama: başlıkta "PUAN", "NOT", "SINAVNOTU" geçen sütun. Bulamazsa kullanıcıya sütun seçtirilir.
   - Soru bazlı sütunlar (S1..Sn) varsa okunur ve soru bazlı analiz yapılır (bkz. 7.6). Bu adımda "Şablon indir" düğmesi bulunur.
   - **Puan kuralları (karar verildi)**:
     - SINAVNOTU (ya da S sütunlarının hepsi) boşsa öğrenci "Girmedi" (−1). 0 yazıyorsa girmiş ve 0 almıştır. "G", "GR", "GİRMEDİ", "-" de girmedi sayılır.
     - S1..Sn varsa ham puan = soru puanlarının toplamı (boş soru 0). SINAVNOTU da dolu ve toplamla uyuşmuyorsa satır numarasıyla uyarı verilir.
     - Hiçbir soru puanı sorunun tam puanını (2 haneye yukarı yuvarlanmışını), toplam maksimum puanı aşamaz; aşarsa satır numarasıyla hata verilir, adım tamamlanmaz.
     - Ondalıklı puan (7,5) kabul edilir; ham puan `PuanYuvarlama` ile tam sayıya yuvarlanır.
     - Yalnız SINAVNOTU varsa ham puan = SINAVNOTU; çıktı analizinde "Soru bazlı puan olmadığı için hesaplanamadı" yazılır, %0 gösterilmez.
     - Puan dosyasında olup sınıf listesinde olmayan numaralar alınmaz; uyarıyla listelenir.
   - Puanlar öğrenci numarasına bağlı taslaktır: liste ya da soru yapısı değişse de korunur, yalnız adımın onayı düşer.
4. **Not Düzenleme**: çoktan seçmelideki tabloyla aynı bileşen (Proje Notları Yükle, Bonus Ekle, Excel'e Aktar, Sınavı Sil, Harf Notu sütunu).
5. **Öğrenme Çıktıları**: aynı bileşen; kitapçık eşleştirmesi açık uçluda hiç görünmez. a(i,s) = öğrencinin s. sorudan aldığı puan, p(s) = sorunun tam puanı.

Sınav sonradan "Açık Uçlu Sınavı Düzenle" sayfasından düzenlenebilir.

## 9. Raporlar

### 9.1 Sınav Başarı Analiz Raporu (çoktan seçmeli)
- Kartlar: Toplam Öğrenci, Ortalama Puan, **Başarı Oranı**, Medyan, Standart Sapma, Min/Maks.
  - **Başarı oranı** = sınava girenler içinde geçme eşiği ve üzerinde puan alanların yüzdesi. Eşik admin ayarıdır (varsayılan 60).
- Genel Bilgiler: ders adı, kodu, sınav türü, sınav formatı, soru sayısı, maks puan.
- **Öğrenci Performans İncelemesi**: öğrenci seçilir; her soruda verdiği cevap, doğru cevap, doğru/yanlış gösterilir.
- **Puan Dağılımı Grafiği**: 0–10 ... 90–100 aralıklarında öğrenci sayısı (çubuk). Altta Min, Maks, Medyan, Std Sapma.
- **Soru Bazlı Başarı Analizi**: her soru için doğru yüzdesi (halka grafik; kırmızı < %50 ≤ sarı < %70 ≤ yeşil).
- **Şık Bazlı Seçenek Dağılımı**: her soru için A–E ve boş seçilme oranları.
- **Yazdır** (yazdırma için ayrı CSS) ve **Excel İndir**.
- Puan dağılımı aralıkları maks. puana oranla yüzdedir; alt sınır aralığa dahildir, 100 son aralıktadır. Kartlar ve dağılım düzeltilmiş puandan hesaplanır.
- Şık dağılımında kitapçık süzgeci (Tümü / A / B ...) vardır; doğru şık kitapçıklarda farklıysa "Tümü"de bu belirtilir.
- **Excel İndir (karar verildi)**: sade analiz Excel'i (Özet, Sorular, Öğrenme Çıktıları + öğrenci çıktı başarıları). Yanında **Resmi Form (TF-BM-SBA-01)** düğmesi (§9.3, Aşama 9); iki format için de.
- **Harf Notu Dağılımı** (Aşama 8): öğrenci incelemesinde harf notu ve şema sırasıyla harf dağılımı (sınava girenler); şema sınav tamamlanırken kopyalanan snapshot'tır. Excel'in Özet sayfasında da.

### 9.2 Açık Uçlu Sınav Analizi
- Kartlar: Toplam Öğrenci, Ortalama, Başarı Oranı, Soru Sayısı. Öğrenci seçince ham/düzeltilmiş puan ve harf notu.
- Puan dağılımı, **Harf Notu Dağılımı** (tooltip: "FF count: 97"), **Öğrenim Çıktıları ve Soru Eşleşmeleri** tablosu (çıktı, eşleşen sorular, başarı oranı). Yazdır, "Derse Geri Dön".
- Soru bazlı başarı: her sorudan alınan ortalama puanın tam puana oranı (yalnız soru bazlı puanı olan öğrenciler). **Şık dağılımı yoktur** (karar verildi). Excel İndir: sade analiz Excel'i.
- Harf notu ve harf notu dağılımı sınava kopyalanan harf şemasıyla hesaplanır (Aşama 8). Aşama 8'den önce tamamlanmış sınavlara migration varsayılan şemayı yazar.

### 9.3 Sınav Excel çıktısı (resmi form)
Fakülte formu **"TF-BM-SBA-01 – Sınav Başarısı Analiz ve Değerlendirme Formu"** biçiminde, 3 sayfa:
1. **Analiz**: başlık bloğu (T.C. Selçuk Üniversitesi, Bilgisayar Mühendisliği Bölümü, ders adı (NÖ+İÖ), form adı; sağda Doküman No, Revizyon Tarihi, Revizyon No, Sayfa No);
   Ders Bilgileri (adı, öğretim türü, kodu, öğretim yılı, sınıfı, dönemi, öğretim elemanı, öğrenci sayısı); Sınav Bilgileri (türü, tarihi, grup sayısı, soru sayısı, öğrenci sayısı, girmeyen öğrenci sayısı, std sapma, ortalama (0–15 dahil/hariç));
   puan aralığı tablosu (88–100, 80–87, 73–79, 66–72, 60–65, 55–59, 50–54, 16–49, 0–15: öğrenci sayısı ve yüzde);
   Öğrenme Çıktıları listesi; "Sınavın Değerlendirmesi" metin kutusu; **Soruların Ders Öğrenme Çıktıları ile İlişkilendirilmesi** matrisi (x işaretli);
   soru başına Puan, Sınıf Ortalaması, **Zorluk Derecesi** (1 Çok Kolay ... 5 Çok Zor); "Sorulara Göre Ortalama Puanlar" ve "Tüm Notlar için Histogram" grafikleri.
2. **Liste**: sıra no, öğrenci no, ad soyad, **Ham Puan** (soru puanlarının toplamı), **Düzeltilmiş Puan** (ek not kalemleri ve elle düzeltmeler dahil) ve soru soru alınan puanlar (S1..Sn); üstte "Sorulara göre ort. puanlar" satırı.
   Ek not kalemi veya elle düzeltme varsa başlığın altına kısa not düşülür (ör. "Düzeltilmiş puan ek not kalemlerini içerir: Proje %30."). Analiz sayfasındaki ortalama ve std sapma etiketleri düzeltilmiş puandan hesaplandığını belirtir.
3. **İOK Kağıt** (İyi / Orta / Kötü kağıt): en yüksek, ortalamaya en yakın ve en düşük puanlı öğrencilerin soru bazlı puanları; başlıkta puan değeri yazılır.
   Not: Mevcut sistemin çıktısında "Orta" ve "Kötü" başlıklarında **#DEĞER! hatası** var. Yeni sistemde bu başlıklar formülle değil, hesaplanmış değerle yazılmalı.
- `[AÇIK]` Gerçek şablon gelince hücre yerleşimi ona birebir uydurulacak. O zamana kadar bu açıklamaya göre üretilir. Üretici `IRaporOlusturucu` arkasındadır.
- **Kararlar (Aşama 9; `gercek-veri/` altında şablon yoktu, bu tarife göre üretildi)**:
  - Form iki sınav formatında da üretilir. Grup sayısı = kitapçık sayısı (açık uçluda 1). Sınav tarihi isteğe bağlıdır (son düzenlemeler): girilmişse yazılır, girilmemişse hücre boş kalır.
    Revizyon Tarihi "-", Revizyon No "00", Sayfa No "1"; bölüm adı ve doküman bilgileri oluşturucu sınıfta sabittir.
  - Puan aralıkları 100 üzerindendir (maks. puan 100 değilse ölçeklenir); yüzde = aralıktaki öğrenci / sınava giren. Ortalama ve std. sapma (n−1) sınavın kendi ölçeğinde,
    "0–15 hariç" ortalama 100 üzerinden 0–15 aralığına düşenleri dışarıda bırakır. Değerler düzeltilmiş puandan.
  - Soru sınıf ortalaması, zorluk ve İOK kağıtları yalnız soru bazlı verisi olan öğrencilerden (çoktan seçmelide optik cevabı olan, açık uçluda soru puanı olan).
    Çoktan seçmelide soru puanı öğrencinin kendi kitapçığındaki puandır (A numarasına göre). Zorluk: çoktan seçmelide doğru oranı, açık uçluda ortalama / tam puan.
  - İyi = en yüksek, Kötü = en düşük, Orta = sınıf ortalamasına (tüm girenler) en yakın düzeltilmiş puan; eşitlikte küçük öğrenci numarası. Başlıklar hesaplanmış değerle yazılır.
  - Analiz sayfasında soru matrisi 20 soruluk bloklara bölünür (sorular sütunlarda). Çıktı listesinde her çıktının başarısı ve ulaşan oranı da yazılır (§7.6).
  - Liste sayfasında girmeyenler dahil tüm öğrenciler ("Girmedi"); üstte "Sorulara göre ort. puanlar" ve tam puan satırları. "Sınavın Değerlendirmesi" boş kutudur.
  - Grafikler yerel Excel grafikleridir (hücrelere bağlı, resim değil). Hiçbir hücrede formül yoktur.
- Zorluk derecesi eşikleri (soru doğru oranına göre): ≥ %80 → 1, %60–79 → 2, %40–59 → 3, %20–39 → 4, < %20 → 5 (ayarlanabilir sabitler).

### 9.4 Dönem Analiz Raporu
- Üstte: Toplam Öğrenci, **Ağırlıklı Ortalama**, **Başarı Oranı**, **Sınav Ağırlığı** ("Vize %40 · Final %60"). Kısayol butonları: Vize, Final, Excel İndir.
- **Sınav Ortalamaları Karşılaştırması** (yatay çubuklar: Vize, Final, Ağırlıklı Ortalama; parantezde öğrenci sayısı) ve ağırlıklı ortalama detayları (min, maks, medyan, std sapma).
- **Dönem Başarı Özeti**: başarılı / başarısız halkaları, toplam; her sınavın kısa istatistikleri.
- **Harf Notu Dağılımı**: çubuğa tıklayınca alttaki liste o harfe filtrelenir. Lejant: "FF: 79, DC: 23, ...".
- **Ağırlıklı Puan Dağılımı** histogramı (ortalamanın bulunduğu aralık vurgulu).
- **Tüm Öğrenci Listesi**: Öğrenci No, Ad Soyad, Vize, Final, Büt, **Etkin Sınav** (final veya bütünleme, hangisi lehine ise), Ağırlıklı Ort., Harf, **Durum** (Geçti / Şartlı / Kaldı), GANO (girildiyse). Harf ve durum filtre düğmeleri (Tümü, AA, ..., FF; Şartlı), arama, sıralama. "GANO Yükle" düğmesi.
- **Excel İndir** → 4 sayfa: **Kurs Özeti** (kod, ad, akademik yıl, toplam sınav sayısı, kayıtlı öğrenci), **Öğrenci Puanları** (no, ad, her sınav için puan + harf), **Sınav İstatistikleri**, **Öğrenme Çıktıları** (sınav türü, çıktı, başarı oranı %). (Aşama 9.)
  Kararlar (Aşama 9): sınav harfleri dönem kaydındaki (snapshot) şemayla 100 üzerinden puana verilir; Öğrenci Puanları'nda etkin sınav, ağırlıklı ortalama, harf, durum,
  GANO ve not ("Sınavlara girmedi", "Vize listesinde yok") sütunları da vardır; Kurs Özeti'nde sonuç sayıları, kurallar ve harf dağılımı; Sınav İstatistikleri'nde dönem
  (ağırlıklı) satırı; Öğrenme Çıktıları'nda her sınav ve dönem (ağırlıklı) satırları.
- **Kararlar (Aşama 8)**:
  - **Öğrenci kümesi**: tamamlanmış vize, final ve bütünleme not tablolarının (göz ardı edilenler hariç) numaraya göre birleşimi. Taslak sınav hesaba katılmaz, raporda uyarı verilir.
  - **Hiçbir sınava girmeyen öğrenci** listede FF / Kaldı görünür ama ayrıca **"Sınavlara girmedi"** diye işaretlenir ve süzülebilir; "Giren" sayılmaz,
    başarı oranına, harf ve ağırlıklı puan dağılımına katılmaz. "Kaldı" süzgeci yalnız sınavlara girip kalanları gösterir.
  - **Eksik liste uyarısı**: öğrenci ana sınav listelerinden (vize ve final; final yoksa bütünleme) birinde yoksa raporun üstünde uyarı verilir, satırda
    "Vize listesinde yok" rozeti çıkar ve "Eksik liste" süzgeciyle listelenir. Bütünleme listesinde olmamak normaldir, uyarı verilmez. Bulunmadığı sınav 0 sayılır.
  - **Maks. puanı 100 olmayan sınav** dönem hesabında ve harf notunda 100 üzerinden ölçeklenir (yuvarlanarak); listede puanlar 100 üzerindendir.
  - Harf süzgeci (grafikteki çubuk ya da düğme) grafikle tutarlı olsun diye yalnız sınavlara girenleri gösterir.
  - **Kural snapshot'ı**: dönem değerlendirmesi ilk açıldığında yönetmeliğin o anki hali (ağırlıklar, harf şeması, geçme eşiği, şartlı harf, GANO eşiği, çıktı eşiği)
    dönem kaydına kopyalanır. Yönetici sonradan değiştirirse rapor değişmez, "Yönetici kuralları değiştirmiş" uyarısı ve onaylı **"Güncel kurallarla yeniden hesapla"** düğmesi çıkar.
    Notlar kopyalanmaz; sınavlardan her açılışta okunur (sınav düzenlenirse dönem raporu da güncellenir).
  - **Dönem çıktı başarısı**: çıktı kimliğine göre; her öğrenci için vize ve etkin sınavdaki (final ya da bütünleme) öğrenci çıktı başarısı sınav ağırlıklarıyla birleştirilir.
    Çıktının olmadığı ya da hesaplanamadığı sınavın ağırlığı diğerine geçer. Sınıf değeri bu öğrenci değerlerinin ortalaması, ulaşan oranı çıktı eşiğine göre.

## 10. Not hesaplama kuralları

- Ağırlıklar admin ayarıdır: vize %40, final %60 (toplam 100 olmalı, arayüz kontrol eder).
- **Bütünleme**: finalin yerine geçer ve aynı ağırlığı taşır. Öğrencinin lehine olan kullanılır: Etkin Sınav = max(final, bütünleme), bütünlemeye girdiyse.
- Ağırlıklı ortalama = vize × 0,40 + etkin sınav × 0,60. Girmediği sınav 0 sayılır (ağırlıklıda), raporlarda "-" gösterilir.
- **Yuvarlama (karar verildi)**: soru puanları ondalıklı tutulur (dinamik dağıtımda 100/30 = 3,33…). Öğrencinin sınav puanı en yakın tam sayıya, yarım yukarı yuvarlanır (72,5 → 73).
  Dönem ağırlıklı ortalaması da tam sayıya yuvarlanır ve harf notu yuvarlanmış değere göre verilir. Yuvarlama tek bir Domain fonksiyonundadır (`PuanYuvarlama`).
- **Geçme kuralı (karar verildi)**: Öğrencinin dersteki durumu üç değerden biridir:
  - **Geçti**: ağırlıklı ortalama ≥ 60 (CC ve üstü).
  - **Şartlı (DC)**: harf notu DC. Öğrenci, **genel not ortalaması (GANO) 2,50 ve üzeri** ise geçer, altındaysa kalır.
  - **Kaldı**: FF (ve DC alıp GANO'su 2,50'nin altında olanlar).
  Eşikler (60, şartlı harf(ler)i, 2,50) admin ayarıdır.
  - GANO bu sistemde bulunmaz. Bu yüzden DC alanlar varsayılan olarak **"Şartlı"** gösterilir. Hoca isterse GANO bilgisini girebilir: Excel ile (`OGRENCINO`, `GANO`) veya tabloda tek tek. GANO girilen DC'liler otomatik "Geçti" ya da "Kaldı" olur.
  - Raporlardaki **başarı oranı** = Geçti / Giren. Şartlılar ayrı gösterilir ("Başarılı 8 · Şartlı 23 · Başarısız 79"). Mevcut sistemdeki gibi DC'lileri doğrudan başarılı saymayız.
  - Final/bütünleme için ayrıca minimum puan şartı yok; ileride gerekirse ayar olarak eklenebilir.
  - Kurallar `SistemAyari` → `NotlandirmaYonetmeligi`'nde (harf şeması, ağırlıklar, geçme eşiği, şartlı harfler, GANO eşiği); düzenleme sayfası Aşama 10'da.
  - GANO 0–4, iki haneye yuvarlanır; dönem kaydına öğrenci numarasıyla bağlıdır. Excel'de listede olmayan numara alınmaz, raporlanır. Boş değer siler.
- **Harf notu şeması**: admin tanımlar. Birden fazla şema olabilir. Her harf için alt sınır. Şemanın sürümü tutulur (bkz. arşiv/snapshot).
  - Sınav bazında da harf notu gösterilir (aynı şema düzeltilmiş puana uygulanır).
  - Varsayılan şema, mevcut sistemdeki gibi 7 harf: **AA-BA-BB-CB-CC-DC-FF**. Alt sınırlar admin tarafından girilir. Varsayılan değerler (değiştirilebilir): AA 90, BA 85, BB 80, CB 70, CC 60, DC 50, FF 0. DC'nin 60 altında kalması geçme kuralıyla tutarlıdır.

## 11. Yönetim paneli (Admin ve Admin + Öğretim Üyesi)

Sol menü: **Şifre Sıfırlama**, **Kullanıcı İşlemleri**, **Notlandırma Yönetmeliği**, **Optik Form Ayarları**. "Geri Dön" ile panoya.
- **Şifre Sıfırlama**: sekmeler Bekleyenler / Onaylananlar / Reddedilenler. Tablo: Ad Soyad, E-posta, Tarih, Durum, İşlem. Altta şifre kuralını anlatan bilgi kutusu.
- **Kullanıcı İşlemleri**: öğretim üyesi ekle (ad soyad, e-posta, personel no, unvan), yönetici yetkisi ver/al, derslere eğitmen ata/çıkar, pasifleştir.
- **Notlandırma Yönetmeliği**: şema seçimi, not ölçeği önizlemesi, harf alt sınırları; Vize/Final ağırlığı (toplam %100 kontrolü ✓), Bütünleme ağırlığı (finale bağlı, salt okunur, not: "Bütünleme, final sınavının yerini alır ve aynı ağırlığa sahiptir."), geçme eşiği.
- **Optik Form Ayarları**: her alan için başlangıç ve bitiş indisi (0 tabanlı, bitiş dahil). Açıklama: "Örneğin bir alan 0'da başlayıp 8'de bitiyorsa Başlangıç: 0, Bitiş: 8 giriniz." Kaydetmeden önce örnek bir .txt satırı üzerinde **canlı önizleme** (alanlar renkli işaretlenir).

**Kararlar (Aşama 10):**
- Geçme eşiği yalnız yönetmelikte tutulur; sınav analizindeki başarı oranı da bu eşiği kullanır. Çıktı eşiği (%50) aynı sayfada düzenlenir.
- Birden çok harf şeması tanımlanabilir, biri etkindir; alt sınırları değişen şema yeni sürüm alır, kullanılan şema silinemez. Şartlı harfler ve GANO eşiği de bu sayfada.
- Yeni kullanıcının ilk şifresi şifre sıfırlamadaki kuralla aynıdır ve ilk girişte değiştirilir. Kullanıcı silinmez, pasifleştirilir.
  Yönetici kendi yetkisini alamaz, kendini pasifleştiremez; dersin son eğitmeni çıkarılamaz.
- Optik önizleme gerçek optik düzeninde örnek satırlarla yapılır; yönetici kendi .txt dosyasını da seçebilir (sunucuya gönderilmez). Sınav türü kodları da burada ayarlanır.

## 12. Yapay zeka modülü (yer tutucu)

- Backend: `IYapayZekaServisi` arayüzü (örn. `SinavYorumuUret(sinavAnalizi)`), şimdilik `BosYapayZekaServisi` döner: "Yapay zeka servisi henüz yapılandırılmadı".
- Öğrenme çıktısı eklerken dersin katalogundaki anlamca benzer çıktıların önerilmesi (`BenzerCiktilariOnerAsync`; §7.6). Arayüz ve boş uygulama hazır, öneri arayüzü servis gelince.
- Ayar: `appsettings` → `YapayZeka:ApiUrl`, `YapayZeka:ApiKey` (boş).
- Arayüz: analiz raporunda "Yapay Zeka Yorumu" kartı, servis yoksa "Yakında" rozeti.

**Kararlar (Aşama 11):** `GET /api/yapay-zeka/durum` servis durumunu verir; kart iki analiz raporunda da (çoktan seçmeli ve açık uçlu) en altta,
yazdırmada gizli. `SinavYorumuUretAsync(SinavYorumuIstegi)` arayüzde hazır (istek öğrenci kişisel verisi içermez: ders, tür, giren sayısı, ortalama,
başarı oranı, çıktı başarıları); boş uygulama "Yapay zeka servisi henüz yapılandırılmadı." döner. Yorum üretme düğmesi servis gelince eklenecek.

## 13. Görsel tasarım

- Mevcut sistemle aynı dil: açık gri arka plan, beyaz kartlar, **sarı vurgu rengi** (Selçuk sarısı, butonlar ve aktif adım), yeşil = tamamlandı, kırmızı = hata/FF.
- Üst çubuk: logo + "Sınav Değerlendirme Sistemi / Selçuk Üniversitesi", sağda kullanıcı menüsü (avatar baş harfleri, ad, çıkış). Admin + Öğretim Üyesi için "Admin Yönetimi" düğmesi.
- Breadcrumb: Sınav Değerlendirme Sistemi › Ders › Sınav Türü › Sayfa.
- Giriş ekranı: solda logo ve sarı-siyah degrade panel, sağda form, altta "© Selçuk Üniversitesi. Tüm hakları saklıdır."
- Bildirimler sağ üstte toast ("Dosya yüklendi", "Proje notları başarıyla yüklendi").
- Tüm arayüz metinleri Türkçe. Yükleme durumlarında iskelet veya spinner ("Analiz verileri yükleniyor...").

### 13.1 Bilgi kutusu (son düzenlemeler)
Her sayfada başlığın yanında "Bilgi" düğmesi; kutu başlığın hemen altında açılır, durumu sayfa (sihirbazda adım) bazında tarayıcıda saklanır, ilk açılışta açıktır.
Metinler tek dosyada (`frontend/src/lib/bilgiMetinleri.ts`): 2–4 kısa cümle, "siz" hitabı, düz ve resmi dil; emoji, ünlem, madde işareti, kalın yazı,
uzun tire ve pazarlama sözcüğü yok (testle denetlenir). Arayüzde derse özgü örnek metin kullanılmaz; sayı ve biçim örnekleri kalabilir.

## 14. Veri modeli (taslak)

`Kullanici`(Id, AdSoyad, Eposta, PersonelNo, Unvan, SifreHash, Roller, MustChangePassword, Aktif)
`SifreSifirlamaTalebi`(Id, KullaniciId, Tarih, Durum, IsleyenId)
`AkademikDonem`(Id, Yil "2026-2027", Donem Güz/Bahar)
`Ders`(Id, Kod, Ad, AkademikDonemId, OgretimTuru, Sinif) · `DersEgitmen`(DersId, KullaniciId)
`Sinav`(Id, DersId, Tur Vize/Final/Butunleme, Format CoktanSecmeli/AcikUclu, Durum Taslak/Tamamlandi, SoruSayisi, MaksPuan, KitapcikSayisi, Tarih, KuralSnapshotJson, SihirbazAdimi)
`CevapAnahtari`(SinavId, Kitapcik, SoruNo, DogruSiklar "A" | "CD", Puan)
`KitapcikSoruEslesme`(SinavId, Kitapcik, SoruNo, ASoruNo)
`SinavOgrencisi`(Id, SinavId, OgrenciNo, AdSoyad, Kitapcik, Cevaplar, HamPuan, Durum Girdi/Girmedi/GozArdi, OptikSatirNo)
`EkNotKalemi`(Id, SinavId, Ad "Proje"/"Sunum"/..., Tur EkPuan/AgirlikliNot, Agirlik, Sira)
`OgrenciEkNot`(EkNotKalemiId, SinavOgrencisiId, Deger, KullaniciId, Tarih)
`ElleDuzeltme`(Id, SinavOgrencisiId, EskiPuan, YeniPuan, Aciklama, KullaniciId, Tarih)
`DonemDegerlendirmesi`(Id, DersId tekil, KurallarJson snapshot, KuralTarihi) · `OgrenciGano`(DegerlendirmeId, OgrenciNo, Gano) (DC şartlı geçme için; opsiyonel)
`SoruPuani`(SinavOgrencisiId, SoruNo, Puan) (açık uçlu soru bazlı veriler için)
`OgrenmeCiktisi`(Id, DersKodu, Aciklama, Sira) · `SinavCiktiSoru`(SinavId, OgrenmeCiktisiId, SoruNo)
`HarfNotuSemasi`(Id, Ad, Surum, Aktif) · `HarfAraligi`(SemaId, Harf, AltSinir) (Aşama 8: tek etkin şema `NotlandirmaYonetmeligi` ayarında JSON; sınava `HarfSemasi` snapshot'ı yazılır. Birden fazla şema Aşama 10'da.)
`SistemAyari`(Anahtar, DegerJson): ağırlıklar, geçme eşiği, optik format, zorluk eşikleri

## 15. Örnek veri ve tohumlama (seed)

- İlk çalıştırmada: admin hesabı (`admin@selcuk.edu.tr`), bir "Admin + Öğretim Üyesi" ve bir "Öğretim Üyesi" demo hesabı, varsayılan ayarlar ve harf şeması.
- `tools/ornek-veri` altında **sahte veri üretici**: 110 öğrencilik sınıf listesi .xlsx, ona uygun optik .txt (A/B kitapçık, 25 soru, 2 numarası boş kayıt, 1 cevap anahtarı satırı, 1 hatalı numara, 2 sınava girmeyen öğrenci), proje notu .xlsx, soru bazlı (S1..S10) açık uçlu puan listesi .xlsx, GANO listesi .xlsx.
  Gerçek okul dosyaları gelene kadar tüm geliştirme ve testler bunlarla yapılır. Gerçek kişi adı kullanılmaz.

## 16. Kabul ölçütleri (demo senaryosu)

1. `docker compose up` ile sistem ayağa kalkar, `http://localhost` açılır.
2. Admin ile giriş → öğretim üyesi ekler → ders atar.
3. Öğretim üyesi ilk girişte şifre değiştirir → ders ekler → Vize (çoktan seçmeli, A/B) sihirbazını örnek dosyalarla tamamlar → analiz raporu → resmi Excel'i indirir.
4. Final (açık uçlu) puan listesiyle girilir → proje notu ve bonus eklenir → analiz.
5. Dönem Değerlendirme açılır → harf dağılımına tıklayıp filtreler → Excel indirir.
6. Admin ağırlık veya harf şemasını değiştirir → **eski dönem raporu değişmez**, yeni hesaplama yeni kuralı kullanır.
7. Önceki akademik yıl seçilerek eski dersler görüntülenir.
8. Öğrenme çıktısı başarıları elle hesaplanan küçük bir örnekle (3 öğrenci, 5 soru, 2 çıktı) birebir aynı çıkar; açık uçlu sınavda soru bazlı puanla çıktı başarısı hesaplanır.
9. DC alan öğrenci "Şartlı" görünür; GANO 2,60 girilince "Geçti", 2,40 girilince "Kaldı" olur.
10. Bir sınava "Proje (%30, ağırlıklı)" ve "Sunum (+ek puan)" kalemleri eklenir; her öğrenciye farklı değer girilir, ayrı sütunlarda görünür ve nota doğru yansır.
11. Tüm backend testleri yeşil, CI geçer.
