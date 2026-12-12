# Veritabanı

SDS, PostgreSQL 16 kullanır. Tablolar EF Core migration'larıyla oluşturulur (`backend/src/Sds.Infrastructure/Veritabani/Migrations/`).
Tablo yapılandırmaları `backend/src/Sds.Infrastructure/Veritabani/Yapilandirmalar/` altındadır. API açılırken bekleyen migration'lar otomatik uygulanır.

Bu belgedeki bilgiler çalışan veritabanından (`information_schema`) okunmuştur. Tablo adları küçük harf ve alt çizgilidir (`sinav_ogrencileri`).
Sütun adları ise C# özellik adlarıyla aynıdır ve büyük harfle başlar (`"OgrenciNo"`). Bu yüzden SQL yazarken sütun adlarını **çift tırnak** içine almanız gerekir.

## Genel bakış

- Tüm `Id` sütunları `uuid` türündedir. Tarih-saat sütunları `timestamp with time zone` (UTC) türündedir. Sınav tarihi ise yalnızca gün tutan `date` türündedir.
- Enum alanları tamsayı olarak saklanır. Değerleri aşağıdaki "Sayı kodları" bölümünde listelenmiştir.
- `jsonb` sütunlar, ayrı tabloya bölmeye değmeyen yapıları tutar. Bunlar soru listeleri, hata listeleri ve kural snapshot'larıdır.
- Bir sınav silinince ona bağlı her şey (dosyalar, öğrenciler, puanlar, düzeltmeler) `ON DELETE CASCADE` ile silinir.
  Kullanıcıya bağlı kayıtlar `RESTRICT` kullanır: kayıtları olan bir kullanıcı silinemez, yalnızca pasif yapılır.

## İlişki şeması

```mermaid
erDiagram
    fakulteler ||--o{ bolumler : "bölümleri"
    bolumler ||--o{ kullanicilar : "çalışanları"
    bolumler ||--o{ dersler : "dersleri"
    kullanicilar ||--o{ ders_egitmenleri : "eğitmenidir"
    dersler ||--o{ ders_egitmenleri : "eğitmenleri"
    kullanicilar ||--o{ ders_yardimcilari : "yardımcısıdır"
    dersler ||--o{ ders_yardimcilari : "yardımcıları"
    dersler ||--o{ rapor_gonderimleri : "gönderilen raporlar"
    rapor_gonderimleri ||--o{ rapor_durum_gecmisi : "durum geçmişi"
    akademik_donemler ||--o{ dersler : "içerir"
    kullanicilar ||--o{ dersler : "oluşturur"
    dersler ||--o{ sinavlar : "Vize/Final/Bütünleme"
    dersler ||--o| donem_degerlendirmeleri : "dönem kuralları"
    kullanicilar ||--o{ sifre_sifirlama_talepleri : "talep eder"
    kullanicilar ||--o{ ogrenme_ciktilari : "oluşturur"

    sinavlar ||--o{ sinav_dosyalari : "yüklenen dosyalar"
    sinav_dosyalari ||--|| sinav_dosya_icerikleri : "dosya baytları"
    sinavlar ||--o{ sinav_optik_kayitlari : "optik satırlar"
    sinavlar ||--o{ sinav_liste_ogrencileri : "sınıf listesi"
    sinavlar ||--o{ sinav_cevap_anahtarlari : "kitapçık başına"
    sinavlar ||--o{ sinav_kitapcik_eslemeleri : "B/C/D -> A"
    sinavlar ||--o{ sinav_ogrencileri : "eşleşmiş öğrenciler"
    sinavlar ||--o{ sinav_puan_kayitlari : "açık uçlu puanlar"
    sinavlar ||--o{ sinav_ek_not_kalemleri : "ek not kalemleri"
    sinav_ek_not_kalemleri ||--o{ sinav_ek_not_degerleri : "öğrenci değerleri"
    sinavlar ||--o{ sinav_elle_duzeltmeler : "elle düzeltmeler"
    sinavlar ||--o{ sinav_ciktilari : "öğrenme çıktıları"
    ogrenme_ciktilari ||--o{ sinav_ciktilari : "kullanıldığı sınavlar"

    kullanicilar {
        uuid Id PK
        varchar Eposta UK
        varchar AdSoyad
        varchar PersonelNo
        int Roller
        uuid BolumId FK
        varchar GuvenlikDamgasi
    }
    dersler {
        uuid Id PK
        uuid AkademikDonemId FK
        uuid BolumId FK
        varchar Kod
        varchar Ad
    }
    sinavlar {
        uuid Id PK
        uuid DersId FK
        int Tur
        int Format
        int Durum
        date SinavTarihi
        jsonb AnalizKurallari
        jsonb HarfSemasi
    }
    sinav_ogrencileri {
        uuid Id PK
        uuid SinavId FK
        varchar OgrenciNo
        int Durum
        numeric HamPuan
        jsonb SoruPuanlari
    }
    ogrenme_ciktilari {
        uuid Id PK
        varchar DersKodu
        varchar Aciklama
    }
    donem_degerlendirmeleri {
        uuid Id PK
        uuid DersId FK
        jsonb Kurallar
    }
    rapor_gonderimleri {
        uuid Id PK
        uuid DersId FK
        int Tur
        int SinavTuru
        int Durum
    }
```

`islem_kayitlari` hiçbir tabloya yabancı anahtarla bağlı değildir: kayıt, kullanıcı ya da ders silinse de olduğu gibi kalır.

Şemada yalnızca önemli sütunlar gösterilmiştir. Tam liste aşağıdadır.
Kullanıcıya giden `RESTRICT` bağlantılarının çoğu (OlusturanId, YukleyenId, KullaniciId) yalnızca "kim yaptı" bilgisini tuttuğu için şemaya çizilmemiştir.

## Tablolar

Sütun tablolarında "Boş" sütunu, alanın `NULL` olabileceğini gösterir.

### Kullanıcılar ve oturum

**`kullanicilar`**: sisteme giriş yapan kişiler.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | Birincil anahtar |
| AdSoyad | varchar | | |
| Eposta | varchar | | Tekil (benzersiz dizin). Giriş adı |
| PersonelNo | varchar | | İlk şifre bundan türetilir |
| Unvan | varchar | evet | |
| SifreHash | text | | ASP.NET Core `PasswordHasher` çıktısı |
| Roller | int | | Bit bayrağı: 1 Dekanlık, 2 Öğretim Elemanı, 4 Bölüm Başkanı, 8 Yardımcı (toplanır; örn. 6 = başkan + öğretim elemanı) |
| MustChangePassword | boolean | | İlk girişte şifre değiştirme zorunluluğu |
| Aktif | boolean | | Pasif kullanıcı giriş yapamaz |
| GuvenlikDamgasi | varchar | | Şifre veya rol değişince yenilenir. Eski token'ları geçersiz kılar |
| BolumId | uuid | evet | → `bolumler` (RESTRICT). Dekanlıkta boş olabilir |

**`giris_denemeleri`**: hatalı giriş sayacı ve kilit. Birincil anahtar `Eposta`'dır.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Eposta | varchar | | Birincil anahtar (küçük harfe çevrilmiş) |
| HataliSayisi | int | | Art arda hatalı deneme sayısı |
| KilitBitis | timestamptz | evet | Dolu ve gelecekteyse giriş kilitlidir |

**`sifre_sifirlama_talepleri`**: "Şifremi unuttum" talepleri. Öğretim elemanı ve yardımcınınkini bölüm başkanı, bölüm başkanınınkini Dekanlık işler.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| KullaniciId | uuid | | → `kullanicilar` (CASCADE) |
| Tarih | timestamptz | | Talep zamanı |
| Durum | int | | 0 Bekleyen, 1 Onaylanan, 2 Reddedilen |
| IsleyenId | uuid | evet | → `kullanicilar` (SET NULL). Talebi işleyen kişi |
| IslemTarihi | timestamptz | evet | |

### Kurum

**`fakulteler`** ve **`bolumler`**: kurum yapısı. Bölümleri Dekanlık yönetir.

| Tablo | Sütunlar |
|---|---|
| fakulteler | Id (uuid), Ad (varchar) |
| bolumler | Id (uuid), FakulteId (uuid → `fakulteler`, RESTRICT), Ad (varchar) |

### Dersler

**`akademik_donemler`**: `(Yil, Donem)` ikilisi tekildir. Dönemi Dekanlık açar, kapatır ve arşivler.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| Yil | varchar | | "2026-2027" biçiminde |
| Donem | int | | 1 Güz, 2 Bahar |
| Durum | int | | 0 Açık, 1 Kapalı (ders eklenmez), 2 Arşiv (salt okunur) |

**`dersler`**: `(AkademikDonemId, Kod)` tekildir. Aynı ders kodu her dönem ayrı bir ders kaydıdır.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| Kod | varchar | | Örn. MAT101 |
| Ad | varchar | | |
| AkademikDonemId | uuid | | → `akademik_donemler` (RESTRICT) |
| OgretimTuru | int | evet | 1 Normal, 2 İkinci, 3 Normal ve İkinci Öğretim |
| Sinif | int | evet | Sınıf düzeyi (1–6) |
| OlusturanId | uuid | | → `kullanicilar` |
| OlusturmaTarihi | timestamptz | | |
| BolumId | uuid | | → `bolumler` (RESTRICT). Dersi bölüm başkanı açar |

**`ders_egitmenleri`**: ders ile öğretim elemanı arasındaki çoka-çok bağlantı tablosu. Birincil anahtar `(DersId, KullaniciId)`'dir.
Ders erişim yetkisi (`DersErisimHandler`) bu tabloya ve `ders_yardimcilari`'na bakar.

| Sütun | Tür | Açıklama |
|---|---|---|
| DersId | uuid | → `dersler` (CASCADE) |
| KullaniciId | uuid | → `kullanicilar` (RESTRICT) |

**`ders_yardimcilari`**: dersin eğitmeninin atadığı yardımcı öğretim elemanları. Birincil anahtar `(DersId, KullaniciId)`.

| Sütun | Tür | Açıklama |
|---|---|---|
| DersId | uuid | → `dersler` (CASCADE) |
| KullaniciId | uuid | → `kullanicilar` (RESTRICT) |
| AtayanId | uuid | Atayan eğitmen |
| Tarih | timestamptz | |

### Rapor gönderme

**`rapor_gonderimleri`**: sınav analizinin ve dönem değerlendirmesinin bölüm başkanlığına gönderim durumu.
`(DersId, Tur, SinavTuru)` tekildir (`NULLS NOT DISTINCT`: dönem değerlendirmesinde sınav türü boştur). Rapor, dayandığı sınav değişince Taslak'a döner.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| DersId | uuid | | → `dersler` (CASCADE) |
| BolumId | uuid | | → `bolumler` (RESTRICT). Raporu gören bölüm başkanlığı |
| Tur | int | | 1 Sınav analizi, 2 Dönem değerlendirmesi |
| SinavTuru | int | evet | Sınav analizinde 1 Vize, 2 Final, 3 Bütünleme |
| Durum | int | | 0 Taslak, 1 Gönderildi, 2 Revizyon İstendi |
| GonderimTarihi | timestamptz | evet | Son gönderim |
| GonderenId | uuid | evet | Son gönderen eğitmen |
| RevizyonAciklamasi | varchar(1000) | evet | Son revizyon isteğinin açıklaması (yeniden gönderilince silinir) |

**`rapor_durum_gecmisi`**: her durum geçişi (gönderme, revizyon isteği, değişiklikle taslağa dönüş).

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| RaporId | uuid | | → `rapor_gonderimleri` (CASCADE) |
| Tarih | timestamptz | | |
| KullaniciId | uuid | evet | Sistem taslağa döndürdüyse boş |
| KullaniciAdi | varchar | | O anki ad ("Sistem" otomatik dönüşte) |
| Durum | int | | Geçilen durum |
| Aciklama | varchar(1000) | evet | Revizyon açıklaması ya da dönüş nedeni |

### İşlem kayıtları

**`islem_kayitlari`**: veri değiştiren her başarılı istek ile giriş ve çıkış (GEREKSINIMLER-v2 §3). Yabancı anahtar yoktur; kullanıcı adı,
rol ve ders etiketi o anki haliyle kopyalanır. Kayıtlar değiştirilmez ve silinmez. `Tarih`, `(BolumId, Tarih)`, `(KullaniciId, Tarih)` ve `DersId` dizinlidir.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| Tarih | timestamptz | | |
| KullaniciId | uuid | evet | Başarısız girişte ya da anonim istekte boş |
| KullaniciAdi | varchar | | |
| Rol | varchar | | İşlemi yaptığı rol (örn. "Yardımcı Öğretim Elemanı"; derste eğitmen mi yardımcı mı olduğuna göre) |
| Tur | int | | İşlem türü (aşağıda) |
| BolumId | uuid | evet | Bölüm başkanının görebilmesi için |
| DersId | uuid | evet | |
| DersEtiketi | varchar | evet | "BIL301 – Veri Yapıları ve Algoritmalar" |
| Sinav | varchar | evet | "Vize", "Final", "Bütünleme" |
| Aciklama | varchar(500) | | Kısa açıklama; yapay zeka çağrısında model adı da yazılır |
| Ayrinti | varchar(8000) | evet | İsteğin içeriği (JSON). Şifre içeren isteklerde yazılmaz |

### Sınav

**`sinavlar`**: her dersin en fazla bir Vize, bir Final ve bir Bütünleme sınavı olur. `(DersId, Tur)` tekildir.
Sihirbazın hangi adımda kaldığı ve hesapta kullanılan kuralların snapshot'ı burada tutulur.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| DersId | uuid | | → `dersler` (RESTRICT) |
| Tur | int | | 1 Vize, 2 Final, 3 Bütünleme |
| Format | int | | 1 Çoktan seçmeli, 2 Açık uçlu |
| Durum | int | | 1 Taslak, 2 Tamamlandı |
| OlusturanId | uuid | | → `kullanicilar` |
| OlusturmaTarihi, GuncellemeTarihi | timestamptz | | |
| SinavTarihi | date | evet | Sınavın yapıldığı gün (isteğe bağlı) |
| OptikFormati | jsonb | evet | Optik dosya okunurken kullanılan alan konumlarının snapshot'ı |
| OnerilenSoruSayisi | int | evet | Optik dosyadan çıkarılan soru sayısı |
| MaksPuan | numeric | | Sınavın tam puanı (100) |
| SoruSayisi | int | evet | Cevap anahtarındaki veya açık uçlu yapıdaki soru sayısı |
| KitapcikSayisi | int | | 1–4 |
| DinamikPuan | boolean | | Soru puanları farklı mı |
| CokluDogru | boolean | | Bir soruda birden çok doğru şık olabilir mi |
| AnahtarOnaylandi, EslestirmeBaslatildi, EslestirmeOnaylandi, NotDuzenlemeOnaylandi | boolean | | Sihirbaz adımlarının durumu |
| AnalizKurallari | jsonb | evet | Tamamlanırken kopyalanan analiz kuralları (başarı eşikleri vb.) |
| HarfSemasi | jsonb | evet | Tamamlanırken kopyalanan harf notu şeması |
| TamamlanmaTarihi | timestamptz | evet | "Kaydet ve Analizi Gör" zamanı |
| KitapcikMetinleri | jsonb | | Onaylanan soru kitapçığı metinleri (yapay zekayla okunup düzeltilmiş): `[{Kitapcik, Sorular: [{SoruNo, Metin, Secenekler, DogruCevap, Puan, Okunamadi}]}]`, varsayılan `[]` |
| Degerlendirme | varchar(4000) | evet | "Sınavın Değerlendirmesi" metni; TF-BM-SBA-01'deki kutuya yazılır |

**`sinav_dosyalari`**: yüklenen optik dosyaları ve sınıf listeleri. `(SinavId, Tur, Sira)` tekildir.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| SinavId | uuid | | → `sinavlar` (CASCADE) |
| Tur | int | | 1 Optik, 2 Sınıf listesi |
| Sira | int | | Aynı türden birden çok dosya varsa sırası |
| DosyaAdi | varchar | | |
| Boyut | bigint | | Bayt |
| YukleyenId | uuid | | → `kullanicilar` |
| YuklemeTarihi | timestamptz | | |
| Kodlama | varchar | evet | Optik dosyada algılanan karakter kodlaması |
| Hatalar, Uyarilar | jsonb | | Okuma sırasında bulunan mesajlar (metin listesi) |
| HataliSatirlar | jsonb | | Okunamayan optik satırları |

**`sinav_dosya_icerikleri`**: dosyanın baytları. Liste sorguları ağırlaşmasın diye ayrı tabloda tutulur.

| Sütun | Tür | Açıklama |
|---|---|---|
| DosyaId | uuid | Birincil anahtar, → `sinav_dosyalari` (CASCADE) |
| Icerik | bytea | Dosyanın kendisi |

**`sinav_optik_kayitlari`**: optik dosyanın her satırı. `(SinavId, SatirNo)` tekildir.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| SinavId | uuid | | → `sinavlar` (CASCADE) |
| SatirNo | int | | Dosyadaki satır numarası |
| OgrenciNo | varchar | | Okunamayan haneler okuyucunun yazdığı gibi (boşluk, `*`, `-`) kalır. Numarası boş satıra `BOS-01` gibi geçici numara verilir |
| NumaraBos | boolean | | Numara alanı tamamen boş |
| AdSoyad | varchar | | |
| Kitapcik | varchar | evet | Formda işaretlenen kitapçık |
| SinavTuruKodu | varchar | evet | Formdaki sınav türü kodu |
| Cevaplar | text | | Her karakter bir soru, boşluk boş cevap |
| EslesenListeOgrenciId | uuid | evet | Eşleştiği `sinav_liste_ogrencileri.Id` (yabancı anahtar tanımlı değil) |
| EslesmeKaynagi | int | evet | 1 Otomatik, 2 Öneri, 3 Elle |
| GozArdi | boolean | | Eşleştirmede yok sayıldı |
| SeciliKitapcik | varchar | evet | Kullanıcının elle seçtiği kitapçık |

**`sinav_liste_ogrencileri`**: sınıf listesindeki her öğrenci.

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | uuid | |
| SinavId | uuid | → `sinavlar` (CASCADE) |
| DosyaSira | int | Hangi sınıf listesi dosyasından geldiği |
| SatirNo | int | Excel'deki satır |
| OgrenciNo, AdSoyad | varchar | |
| GozArdi | boolean | Listede olup sınava alınmayacak öğrenci |

**`sinav_cevap_anahtarlari`**: kitapçık başına cevap anahtarı. Birincil anahtar `(SinavId, Kitapcik)`'tır.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| SinavId | uuid | | → `sinavlar` (CASCADE) |
| Kitapcik | varchar | | A, B, C, D |
| KaynakSatirNo | int | evet | Anahtar optik dosyadan alındıysa satırı |
| Sorular | jsonb | | Soru listesi: doğru şık(lar), puan, iptal bilgisi |

**`sinav_kitapcik_eslemeleri`**: B, C, D kitapçıklarının sorularının A kitapçığında hangi soruya denk geldiği. Birincil anahtar `(SinavId, Kitapcik)`'tır.

| Sütun | Tür | Açıklama |
|---|---|---|
| SinavId | uuid | → `sinavlar` (CASCADE) |
| Kitapcik | varchar | |
| ASorulari | jsonb | Sıra sıra A kitapçığındaki soru numaraları |
| SikEslemeleri | jsonb (boş olabilir) | Sıra sıra şık eşlemesi ("CABD": bu kitapçığın A şıkkı A'da C'dir); girilmeyen soru `null` |

**`sinav_ogrencileri`**: eşleştirme onaylanınca oluşan son öğrenci listesi. Not düzenleme ve analiz bu tabloyu kullanır.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| SinavId | uuid | | → `sinavlar` (CASCADE) |
| OgrenciNo, AdSoyad | varchar | | |
| Durum | int | | 1 Girdi, 2 Girmedi, 3 Göz ardı |
| OptikSatirNo | int | evet | Eşleştiği optik satır |
| Kitapcik | varchar | evet | |
| Cevaplar | text | evet | |
| EslesmeKaynagi | int | evet | 1 Otomatik, 2 Öneri, 3 Elle |
| HamPuan | numeric | evet | Soru puanlarının toplamı |
| SoruPuanlari | jsonb | evet | Soru başına alınan puan |

**`sinav_puan_kayitlari`**: açık uçlu sınavda öğrenci başına girilen puanlar. Birincil anahtar `(SinavId, OgrenciNo)`'dur.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| SinavId | uuid | | → `sinavlar` (CASCADE) |
| OgrenciNo | varchar | | |
| SoruPuanlari | jsonb | evet | Soru başına puan |
| SinavNotu | numeric | evet | Yalnızca toplam not girildiyse |
| Kaynak | int | | 1 Sınıf listesi, 2 Puan dosyası, 3 Elle |
| SatirNo | int | evet | Kaynak dosyadaki satır |
| KullaniciId | uuid | | → `kullanicilar` |
| Tarih | timestamptz | | |

### Not düzenleme

**`sinav_ek_not_kalemleri`**: sınava eklenen adlı not kalemleri ("Proje %30", "Bonus").

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| SinavId | uuid | | → `sinavlar` (CASCADE) |
| Ad | varchar | | |
| Tur | int | | 1 Ek puan (doğrudan eklenir), 2 Ağırlıklı not |
| Agirlik | numeric | evet | Ağırlıklı notta yüzde |
| Sira | int | | Sütun sırası |
| OlusturanId | uuid | | → `kullanicilar` |
| OlusturmaTarihi | timestamptz | | |

**`sinav_ek_not_degerleri`**: kalem başına öğrenci değeri. Birincil anahtar `(KalemId, OgrenciNo)`'dur.

| Sütun | Tür | Açıklama |
|---|---|---|
| KalemId | uuid | → `sinav_ek_not_kalemleri` (CASCADE) |
| OgrenciNo | varchar | |
| Deger | numeric | |
| KullaniciId | uuid | → `kullanicilar` |
| Tarih | timestamptz | |

**`sinav_elle_duzeltmeler`**: elle yapılan her not değişikliği. Kayıtlar silinmez, sırayla eklenir. `(SinavId, Sira)` tekildir.

| Sütun | Tür | Boş | Açıklama |
|---|---|---|---|
| Id | uuid | | |
| SinavId | uuid | | → `sinavlar` (CASCADE) |
| Sira | int | | Sınav içindeki sıra |
| OgrenciNo | varchar | | |
| Alan | int | | 1 Ham puan, 2 Düzeltilmiş puan |
| EskiPuan, YeniPuan | numeric | evet | `YeniPuan` boşsa düzeltme geri alınmıştır |
| HesaplananPuan | numeric | evet | O anda sistemin hesapladığı değer |
| Aciklama | varchar | evet | Gerekçe ("itiraz: 7. sorunun cevabı düzeltildi") |
| GirmeyeneGirildi | boolean | | Sınava girmedi görünen öğrenciye not verildi |
| KullaniciId | uuid | | → `kullanicilar` |
| Tarih | timestamptz | | |

### Öğrenme çıktıları

**`ogrenme_ciktilari`**: ders koduna bağlı öğrenme çıktısı havuzu. `dersler` tablosuna yabancı anahtarla değil, `DersKodu` ile bağlıdır.
Böylece aynı kodlu dersin sonraki dönemleri de aynı çıktıları kullanabilir.

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | uuid | |
| DersKodu | varchar | |
| Aciklama | varchar | Çıktının metni |
| OlusturanId | uuid | → `kullanicilar` |
| OlusturmaTarihi, GuncellemeTarihi | timestamptz | |

**`sinav_ciktilari`**: bir sınavda kullanılan çıktılar ve ilgili sorular. `(SinavId, OgrenmeCiktisiId)` tekildir.

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | uuid | |
| SinavId | uuid | → `sinavlar` (CASCADE) |
| OgrenmeCiktisiId | uuid | → `ogrenme_ciktilari` (RESTRICT) |
| Sira | int | ÖÇ1, ÖÇ2 sırası |
| Aciklama | varchar | Sınav anındaki metnin kopyası (havuzdaki metin değişse de rapor aynı kalır) |
| Sorular | jsonb | A kitapçığına göre soru numaraları |

### Dönem değerlendirme

**`donem_degerlendirmeleri`**: ders başına bir kayıt (`DersId` tekil). Dönem notunu hesaplamada kullanılan kuralların snapshot'ını tutar.

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | uuid | |
| DersId | uuid | → `dersler` (CASCADE) |
| Kurallar | jsonb | Vize/final ağırlıkları, bütünleme kuralı, harf şeması, geçme koşulları |
| KuralTarihi | timestamptz | Kuralların kopyalandığı an |
| KuralKopyalayanId | uuid | → `kullanicilar` |

### Ayarlar

**`sistem_ayarlari`**: yönetim panelinden değiştirilen ayarlar. Her satır bir anahtar ve bir JSON değerdir.

| Sütun | Tür | Açıklama |
|---|---|---|
| Anahtar | varchar | Birincil anahtar |
| DegerJson | jsonb | Ayarın değeri |
| GuncellemeTarihi | timestamptz | |

Kullanılan anahtarlar şunlardır: `OptikFormat` (optik alan konumları), `OptikSinavTuruKodlari`, `AnalizKurallari`, `NotlandirmaYonetmeligi` ve `HarfNotuSemalari`.
Sınav veya dönem tamamlanınca bunların o anki değerleri ilgili kayda kopyalanır. Ayar sonradan değişse de eski raporlar değişmez.

**`__EFMigrationsHistory`**: EF Core'un uyguladığı migration'ların listesi. Elle değiştirilmemelidir.

## Sayı kodları

| Alan | Değerler |
|---|---|
| `kullanicilar.Roller` | 1 Dekanlık, 2 Öğretim Elemanı, 4 Bölüm Başkanı, 8 Yardımcı (bit bayrağı) |
| `akademik_donemler.Donem` | 1 Güz, 2 Bahar |
| `akademik_donemler.Durum` | 0 Açık, 1 Kapalı, 2 Arşiv |
| `rapor_gonderimleri.Tur` | 1 Sınav analizi, 2 Dönem değerlendirmesi |
| `rapor_gonderimleri.Durum`, `rapor_durum_gecmisi.Durum` | 0 Taslak, 1 Gönderildi, 2 Revizyon İstendi |
| `islem_kayitlari.Tur` | 1 Giriş, 2 Çıkış, 3 Şifre değiştirme, 4 Şifre talebi, 5 Şifre sıfırlama, 6 Kullanıcı işlemi, 7 Rol atama, 8 Yardımcı atama, 9 Eğitmen atama, 10 Bölüm işlemi, 11 Dönem işlemi, 12 Ders işlemi, 13 Sınav oluşturma, 14 Sınav silme, 15 Sınav girişi, 16 Cevap anahtarı, 17 Eşleştirme, 18 Not değişikliği, 19 Ek not, 20 Öğrenme çıktısı, 21 Adım tamamlama, 22 Rapor gönderme, 23 Rapor revizyonu, 24 Ayar değişikliği, 25 Yapay zeka, 26 Ders aktarımı |
| `dersler.OgretimTuru` | 1 Normal, 2 İkinci, 3 Normal ve İkinci Öğretim |
| `sinavlar.Tur` | 1 Vize, 2 Final, 3 Bütünleme |
| `sinavlar.Format` | 1 Çoktan seçmeli, 2 Açık uçlu |
| `sinavlar.Durum` | 1 Taslak, 2 Tamamlandı |
| `sinav_dosyalari.Tur` | 1 Optik, 2 Sınıf listesi |
| `sinav_ogrencileri.Durum` | 1 Girdi, 2 Girmedi, 3 Göz ardı |
| `EslesmeKaynagi` | 1 Otomatik, 2 Öneri, 3 Elle |
| `sinav_puan_kayitlari.Kaynak` | 1 Sınıf listesi, 2 Puan dosyası, 3 Elle |
| `sinav_ek_not_kalemleri.Tur` | 1 Ek puan, 2 Ağırlıklı not |
| `sinav_elle_duzeltmeler.Alan` | 1 Ham puan, 2 Düzeltilmiş puan |
| `sifre_sifirlama_talepleri.Durum` | 0 Bekleyen, 1 Onaylanan, 2 Reddedilen |

## Veritabanını açmak

Bağlantı bilgileri proje kökündeki `.env` dosyasındadır: `POSTGRES_DB`, `POSTGRES_USER` ve `POSTGRES_PASSWORD`. Varsayılan veritabanı ve kullanıcı adı `sds`'dir.
`docker-compose.yml`, `db` servisinin 5432 portunu bilgisayarınıza açar. Bu yüzden veritabanına hem konteyner içinden hem de dışarıdan bağlanabilirsiniz.

### psql ile

Konteynerin içindeki psql ile bağlanmak için bilgisayarınıza bir şey kurmanız gerekmez:

```bash
docker compose up -d db
docker compose exec db psql -U sds -d sds
```

Bilgisayarınızda psql kuruluysa (`sudo pacman -S postgresql-libs`) doğrudan bağlanabilirsiniz. Şifre `.env` dosyasındaki `POSTGRES_PASSWORD` değeridir:

```bash
psql -h localhost -p 5432 -U sds -d sds
```

İşe yarayan komutlar:

```sql
\dt                         -- tabloları listeler
\d sinavlar                 -- bir tablonun sütunlarını ve dizinlerini gösterir
\x auto                     -- geniş satırları alt alta gösterir

-- Sütun adları çift tırnak ister:
SELECT d."Kod", s."Tur", s."Durum", s."SinavTarihi"
FROM sinavlar s JOIN dersler d ON d."Id" = s."DersId"
ORDER BY d."Kod", s."Tur";

-- jsonb alanlarını okunur göstermek için:
SELECT jsonb_pretty("DegerJson") FROM sistem_ayarlari WHERE "Anahtar" = 'OptikFormat';

\q                          -- çıkış
```

### DBeaver ile

1. DBeaver'ı kurun (`sudo pacman -S dbeaver`) ve açın.
2. Üst menüden **Veritabanı → Yeni Veritabanı Bağlantısı**'nı seçin, listeden **PostgreSQL**'i işaretleyip **İleri**'ye basın.
3. **Ana** sekmesini şöyle doldurun: Host `localhost`, Port `5432`, Veritabanı `sds`, Kullanıcı adı `sds`, Şifre `.env` dosyasındaki `POSTGRES_PASSWORD`.
4. Sürücü ilk kez kullanılıyorsa DBeaver indirmeyi önerir. Onaylayın.
5. **Bağlantıyı Test Et** ile kontrol edip **Bitir**'e basın.
6. Sol panelde `sds → Şemalar → public → Tablolar` altında tüm tablolar görünür. Bir tabloya çift tıklayınca **Veri** sekmesinde satırları,
   **ER Diyagramı** sekmesinde ilişkileri görebilirsiniz.

Veritabanının API çalışırken değiştirilmesi önerilmez. Veriler yalnızca bakmak içinse SQL düzenleyicisinde yalnızca `SELECT` kullanın.
Bağlantı ayarlarındaki **Salt okunur bağlantı** kutusunu da işaretleyebilirsiniz.

## Yedek ve geri yükleme

`./demo-veri-hazirla.sh --docker`, veritabanını silmeden önce `../sds-yedekler/` altına `pg_dump` yedeği alır. Elle yedek almak ve geri yüklemek için:

```bash
docker compose exec -T db pg_dump -U sds -d sds > yedek.sql
docker compose exec -T db psql -U sds -d sds < yedek.sql   # boş bir veritabanına
```
