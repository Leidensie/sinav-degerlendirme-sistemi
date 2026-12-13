# SDS – Sınav Değerlendirme Sistemi

Selçuk Üniversitesi için optik okuyucu çıktısından not, harf notu, öğrenme çıktısı analizi ve resmi Excel raporları üreten web sistemi.

- **Backend**: ASP.NET Core 8 Web API, EF Core + PostgreSQL 16, JWT, ClosedXML
- **Frontend**: React 18 + TypeScript + Vite, Tailwind CSS, TanStack Query
- **Altyapı**: tek Docker imajı (API derlenmiş arayüzü de sunar), Docker Compose (yerel), Render + Neon PostgreSQL (canlı), GitHub Actions

**Canlı sistem:** https://sds-k7tj.onrender.com (ücretsiz sunucuda çalışır; bir süre kullanılmazsa uyku moduna geçer, ilk açılış yaklaşık 1 dakika sürebilir).

## Belgeler

| Dosya | İçerik |
|---|---|
| [`docs/kilavuz/`](docs/kilavuz/README.md) | **Kullanım kılavuzları**: Dekanlık, Bölüm Başkanı, Öğretim Elemanı ve Yardımcı için ekran görüntülü kılavuzlar (Markdown + Word) |
| [`docs/GEREKSINIMLER.md`](docs/GEREKSINIMLER.md) | Sistemin ne yapması gerektiği: ekranlar, kurallar, hesap tanımları, raporlar |
| [`docs/GEREKSINIMLER-v2.md`](docs/GEREKSINIMLER-v2.md) | Geri bildirim sonrası değişiklikler (roller, işlem kayıtları, yapay zeka, turlar, canlıya alma); çelişkide bu geçerlidir |
| [`docs/NASIL-CALISIR.md`](docs/NASIL-CALISIR.md) | Kuralların kodda nasıl uygulandığı: optik okuma, eşleştirme, puan ve yuvarlama, istatistik, dönem hesabı, güvenlik, istek akışı |
| [`docs/VERITABANI.md`](docs/VERITABANI.md) | Tablolar, sütunlar, ilişkiler (mermaid şeması), psql ve DBeaver ile bağlanma, yedek |
| [`docs/KURULUM.md`](docs/KURULUM.md) | Geliştirme makinesinin kurulumu (CachyOS / Arch) |
| [`docs/ILERLEME.md`](docs/ILERLEME.md) | Aşama aşama yapılanlar, bilinen eksikler |
| [`docs/ozet.md`](docs/ozet.md) | Son düzenlemelerin özeti: değişiklikler, bilgi metinleri, temizlik listesi, elle test listesi |

## Hızlı başlangıç (Docker ile tek komut)

Gerekenler: Docker + Docker Compose v2.

```bash
cp .env.example .env
# .env içinde en az şunları doldurun:
#   POSTGRES_PASSWORD=<güçlü bir şifre>   (ConnectionStrings__Varsayilan satırındaki şifreyle aynı olmalı; o satır yalnız yerel geliştirme içindir)
#   Jwt__Anahtar=<openssl rand -base64 48 çıktısı>
#   Tohumlama__DekanlikEposta / Tohumlama__DekanlikSifre               (başlangıç hesapları, aşağıya bakın)
#   Tohumlama__BolumBaskaniEposta / Tohumlama__BolumBaskaniSifre
docker compose up --build
```

Hazır olunca: **http://localhost** (port doluysa `.env`'de `WEB_PORT=8080` → http://localhost:8080).

| Servis | Ne yapar |
|---|---|
| `db` | PostgreSQL 16; veriler `sds-db` biriminde kalır (5432 yerel geliştirme için de açık) |
| `uygulama` | Kökteki `Dockerfile`'dan tek imaj: ASP.NET Core API + derlenmiş React arayüzü (`wwwroot`). Açılışta migration'ları uygular, varsayılan ayarları ve (boş veritabanında) başlangıç hesaplarını ekler. Canlıda (Render) çalışan imajın aynısıdır |

Durdurmak: `docker compose down` (veriler korunur) · Veritabanını da silmek: `docker compose down -v`.

### Temiz kurulum ve başlangıç hesapları

Varsayılan kurulum **temizdir**: demo kullanıcı, ders ya da öğrenci verisi yoktur. Veritabanında hiç kullanıcı yokken API yalnız iki hesap açar:

| Hesap | Rol | E-posta ve geçici şifre |
|---|---|---|
| Dekanlık | Dekanlık | `Tohumlama__DekanlikEposta`, `Tohumlama__DekanlikSifre` |
| Bölüm başkanı | Bölüm Başkanı, Bilgisayar Mühendisliği | `Tohumlama__BolumBaskaniEposta`, `Tohumlama__BolumBaskaniSifre` |

- Geçici şifre en az 12 karakter olmalı, harf ve rakam içermelidir. Örnek üretim: `printf 'Gecici-%s-7\n' "$(openssl rand -hex 4)"`.
- İlk girişte şifre değiştirmek zorunludur.
- Değerler eksik ya da kurala aykırıysa API açılmaz ve eksikleri tek tek listeler.
- Kullanıcısı olan veritabanında bu değişkenler okunmaz, var olan hesaplar değiştirilmez.
- İsteğe bağlı: `Tohumlama__DekanlikAdSoyad`, `Tohumlama__BolumBaskaniAdSoyad`, `...PersonelNo` (sonradan da değiştirilebilir).

Bundan sonra Dekanlık dönemi açar, bölüm başkanı öğretim elemanı hesaplarını ve dersleri ekler. Her rol ilk girişinde kısa bir tanıtım turu görür.

### Demo hesapları

Yalnız demo betikleri açar (`./demo-baslat.sh` ve `./demo-veri-hazirla.sh`, `Tohumlama__DemoVeri=true` ile; yalnız yerel/test ortamı, ilk girişte şifre değiştirme istenmez):

| Rol | E-posta | Şifre |
|---|---|---|
| Dekanlık | `dekanlik@selcuk.edu.tr` | `Dekanlik.2026!` |
| Bölüm Başkanı + Öğretim Elemanı | `bolum.baskani@selcuk.edu.tr` | `Baskan.2026!` |
| Öğretim Elemanı | `hoca@selcuk.edu.tr` | `Hoca.2026!` |
| Öğretim Elemanı | `hoca2@selcuk.edu.tr` | `Hoca2.2026!` |
| Yardımcı Öğretim Elemanı | `yardimci@selcuk.edu.tr` | `Yardimci.2026!` |

Hepsi "Teknoloji Fakültesi / Bilgisayar Mühendisliği" bölümündedir. Canlı ve gerçek kurulumda `Tohumlama__DemoVeri` her zaman `false` kalır (varsayılan).
Yeni hesapları bölüm başkanı (Bölüm Yönetimi › Bölüm Kullanıcıları), bölüm başkanlarını Dekanlık (Bölümler) açar; ilk şifre rastgele üretilir ve yalnız bir kez gösterilir.

### Demo verisi

Örnek ders ve sınavları yüklemek için (önkoşul: `curl`, `jq`, .NET 8 SDK – örnek dosyaları üretmek için):

```bash
./demo-veri-hazirla.sh --docker
```

> ⚠️ Betik veritabanını **siler** ve yeniden kurar; silmeden önce `../sds-yedekler/<db>-<tarih>.sql` olarak yedekler.

Betik API üzerinden gerçek akışı izler: Dekanlık 2026-2027 Güz dönemini açar, bölüm başkanı dersleri ekleyip `hoca@selcuk.edu.tr`'yi eğitmen atar,
hoca BIL301'e `yardimci@selcuk.edu.tr`'yi yardımcı atar ve sınavları girer:
- **BIL301 Veri Yapıları ve Algoritmalar**: çoktan seçmeli Vize (A/B kitapçık, Proje %30, 2 öğrenme çıktısı) ve açık uçlu Final tamamlanmış; analizler hazır.
- **MAT102 Ayrık Matematik**: boş, canlı sınav girişi için. Örnek dosyalar: `tools/ornek-veri/cikti/` (`optik.txt`, `sinif-listesi.xlsx`, `cevap-anahtari.txt`, `proje-notlari.xlsx` …).

## Demo senaryosu (yaklaşık 10 dakika)

1. **Giriş**: `hoca@selcuk.edu.tr` / `Hoca.2026!` → ders panosu (BIL301, MAT102). BIL301 sayfasının altında Yardımcı Öğretim Elemanları kartı.
2. **Hazır analiz**: BIL301 › Vize › *Analiz Raporu*: kartlar, puan ve harf dağılımı, öğrenme çıktıları, soru başarıları, şık dağılımı, öğrenci incelemesi,
   İyi / Orta / Kötü Kağıtlar (her gruptan 1–10 kağıt), *Sınavın Değerlendirmesi* kartı (elle ya da yapay zeka taslağıyla). **Excel İndir**, **Resmi Form (TF-BM-SBA-01)** ve **İOK Excel** düğmeleri.
3. **Canlı sınav girişi**: MAT102 › Vize › Sihirbaz (çoktan seçmeli):
   1. Dosyalar: `optik.txt` + `sinif-listesi.xlsx`
   2. Cevap anahtarı: "Optikten Seç" (000000000 satırları), 25 soru × 4 puan
   3. Eşleştirme: önerileri onayla
   4. Not düzenleme: istenirse `proje-notlari.xlsx` ile Proje %30
   5. Öğrenme çıktıları: B kitapçığını `cevap-anahtari.txt`'teki eşlemeyle eşleştir, çıktıları yaz → Tamamla → Analiz.
4. **Dönem değerlendirme**: BIL301 › Dönem Değerlendirme: ağırlıklı ortalama, harf notu, Geçti/Şartlı/Kaldı (DC alan öğrenci Şartlı); **Excel İndir** (4 sayfa).
   BIL301 sayfasındaki **Raporlar** kartından Vize analizini ve dönem değerlendirmesini **Bölüme Gönder**. Kullanıcı menüsü › İşlem Kayıtlarım.
5. **Bölüm başkanı**: çıkış yapıp `bolum.baskani@selcuk.edu.tr` / `Baskan.2026!` → üst çubukta Derslerim ve Bölüm Yönetimi:
   - Bölüm Dersleri: açık döneme ders ekle, düzenle, sil, eğitmen ata.
   - **Bologna'dan Ders Verisi Aktar** (Bölüm Dersleri sayfasında):
     - **Bologna Sitesinden** (internet gerekir): Bologna'dan Oku → "x / y ders kontrol edildi" → karşılaştırma ve "E-posta gerekli" listesi
       (demo kullanıcıları gerçek hocalarla eşleşmez) → Eksik E-postaları Excel ile Tamamla.
     - **Excel Şablonundan**: `tools/ornek-veri/bologna/ornek-ders-verisi.xlsx`'i yükle → Önizle
       (yeni / değişen / aynı / kaynakta yok; Bahar dönemi açık değilse Bahar dersleri atlanır) → Onayla ve Uygula → geçici şifre listesini indir.
   - Bölüm Kullanıcıları: öğretim elemanı/yardımcı ekle (geçici şifre bir kez gösterilir), rol ver, pasifleştir, şifre sıfırla.
   - Şifre Sıfırlama: bölümdeki kullanıcıların "Şifremi unuttum" talepleri.
   - Raporlar: gönderilen raporu salt okunur aç, **Revizyon İste** (hoca Raporlar kartında açıklamayı görür).
   - İşlem Kayıtları: bölümdeki işlemler, filtreler ve Excel.
6. **Dekanlık**: `dekanlik@selcuk.edu.tr` / `Dekanlik.2026!`:
   - Bölümler: bölüm ekle, bölüm başkanı ata, başkanın şifresini sıfırla.
   - Akademik Dönemler: dönem aç, kapat, arşivle (arşiv salt okunur, geri alınamaz).
   - Notlandırma Yönetmeliği ve Optik Form Ayarları (canlı önizleme, "Kendi .txt dosyanla dene").
   - Şifre Sıfırlama: bölüm başkanlarının talepleri.
   - Raporlar ve İşlem Kayıtları: tüm fakülte.
7. **Yardımcı**: `yardimci@selcuk.edu.tr` / `Yardimci.2026!` → yalnız BIL301 ("Yardımcı" rozeti); sınav işlemleri açık, yardımcı atama kartı yok.

## Yerel geliştirme

Gerekenler: .NET 8 SDK, Node 22, Docker (yalnız veritabanı için). Ayrıntılı makine kurulumu: [`docs/KURULUM.md`](docs/KURULUM.md).

```bash
cp .env.example .env              # şifre ve JWT anahtarını doldurun
docker compose up -d db           # yalnız veritabanı
cd backend && dotnet run --project src/Sds.Api     # API: http://localhost:5080 (Swagger: /swagger)
cd frontend && npm install && npm run dev           # http://localhost:5173 (/api → 5080)
```

Kısayollar: `./demo-baslat.sh` (db + API + web arka planda), `./demo-durdur.sh`, `./demo-veri-hazirla.sh` (geliştirme sunucularıyla demo verisi).

### Testler

```bash
cd backend && dotnet test          # birim + entegrasyon (entegrasyon testleri Testcontainers ile kendi PostgreSQL'ini açar; Docker gerekir)
cd frontend && npm run lint && npm test && npm run build
```

CI (GitHub Actions) her PR'da aynı adımları çalıştırır; ayrıca tek imajı derler, temiz kurulumla açar ve Render gibi `PORT` verilerek açılmasını dener.

### Proje yapısı

```
backend/   Sds.Domain (saf iş kuralları) · Sds.Application (servisler) · Sds.Infrastructure (EF Core, Excel) · Sds.Api · tests/
frontend/  src/features/<özellik> · src/components/ui · src/lib
tools/ornek-veri/   sahte test verisi üretici
docs/      gereksinimler, nasıl çalışır, veritabanı, kurulum, ilerleme, özet
```

## Bologna ders verisi aktarımı

Bölüm başkanı, bölümün derslerini, öğrenme çıktılarını, öğretim elemanı/yardımcı hesaplarını ve ders atamalarını toplu aktarır
(Bölüm Yönetimi › Bölüm Dersleri › **Bologna'dan Ders Verisi Aktar**). İki kaynak vardır: Bologna sitesi ve Excel şablonu. İkisi de aynı
önizleme, karşılaştırma ve onay akışından geçer.

### Bologna sitesinden

- **Kaynak:** Selçuk Üniversitesi Bologna sitesinin (`https://bologna.selcuk.edu.tr`) giriş gerektirmeyen sayfaları: lisans birim listesi
  (program, fakülte ve bölüm adından bulunur), programın Dersler sayfası (yarıyıl, kod, ad, AKTS, zorunlu/seçmeli, koordinatör) ve her dersin
  ayrıntısı (teorik/uygulama saati, öğretim elemanları, ders öğrenme çıktıları). Sitede **ulusal kredi, öğretim türü (NÖ/İÖ) ve e-posta yoktur.**
- **Okuma:** arka planda çalışır; ekranda "x / y ders kontrol edildi". Siteye aynı anda en fazla 3 istek gider, her istek 20 sn zaman aşımlı ve
  bir kez yeniden denenir. Bilgisayar Mühendisliği: zorunlu 44 ders ~70 sn, seçmeliler dahil 118 ders ~3 dk. Okunan veri 30 dakika saklanır
  (yıl değiştirip yeniden önizlemek için siteye tekrar gidilmez). Site erişilemezse Türkçe hata ve "Excel Şablonuyla Aktar" önerisi çıkar.
- **Dersler:** yarıyıl tekse Güz, çiftse Bahar dönemine açılır; sınıf ⌈yarıyıl/2⌉. "Seçmeli dersleri de al" seçilmezse yalnız zorunlu dersler gelir.
  Kredi ve öğretim türü boş gelir, sistemdeki değer korunur. Ders adları Bologna'daki gibi (büyük harf) yazılır.
- **Hocalar:** dersin "Öğretim Elemanı" satırları, yoksa (seçmelilerde olduğu gibi) koordinatör. Unvan atılır ("DOÇ.DR. ..."), ad Türkçe harfler
  sadeleştirilerek bölümdeki kullanıcılarla karşılaştırılır. Bölümde bu adla tek kullanıcı varsa derse atanır (bilgileri değişmez). Eşleşmeyen
  ya da aynı adla birden çok kullanıcısı olan hoca **"E-posta gerekli"** listesine girer: hesabı açılmaz, derse atanmaz.
- **Eksik e-postalar:** "Eksik E-postaları Excel ile Tamamla" okunan dersleri, çıktıları ve hocaları Excel şablonu biçiminde indirir; eşleşen
  hocaların e-postası dolu, eşleşmeyenlerin E-posta ve Personel No hücreleri boştur. Personel sayfası doldurulup **Excel Şablonundan** yüklenir;
  DersAtamaları sayfasında e-posta boşsa kişi "Ad Soyad"ından Personel sayfasında bulunur.
- **Ayarlar:** `Bologna__TemelAdres` (varsayılan `https://bologna.selcuk.edu.tr`), `Bologna__EsZamanliIstek` (1–3, varsayılan 3),
  `Bologna__ZamanAsimiSaniye` (varsayılan 20), `Bologna__Programlar__<bölüm kimliği>` (program kodu; boşsa addan bulunur, örn.
  `teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans`).
- **Site biçimi değişirse:** yalnız `BolognaSayfalari` (ayrıştırıcı) değişir; testleri `backend/tests/TestVerisi/Bologna/`'daki kaydedilmiş
  sayfalarla (hoca adları sahte) çalışır, gerçek site çağrılmaz.

### Excel şablonundan

- **Şablon:** "Boş Şablonu İndir" ile gelir. Sayfalar: `Dersler` (kod, ad, yarıyıl, dönem, öğretim türü, kredi, AKTS),
  `ÖğrenmeÇıktıları` (ders kodu, sıra, metin), `Personel` (ad soyad, e-posta, personel no, unvan, rol), `DersAtamaları` (ders kodu, e-posta, rol, isteğe bağlı ad soyad).
  Dolu örnek: `tools/ornek-veri/bologna/ornek-ders-verisi.xlsx` (`cd tools/ornek-veri && dotnet run -- bologna` ile yeniden üretilir).
- **Önizleme:** dosya sistemle karşılaştırılır: yeni, değişen (farklarıyla), aynı, sistemde olup kaynakta olmayan, atlanacak (dönemi açılmamış
  ya da kapalı). Hatalı satırlar sayfa ve satır numarasıyla listelenir, hata varken uygulanamaz. Önizleme hiçbir şeyi değiştirmez.
- **Uygulama:** bölüm başkanı onaylayınca tek işlemde uygulanır. Hiçbir şey silinmez, rol alınmaz, atama kaldırılmaz. Önizlemeden sonra veri
  değiştiyse reddedilir (parmak izi). Açılan hesapların geçici şifreleri yalnız yanıttaki tek seferlik Excel'de gelir, sunucuda saklanmaz.
- **Öğrenme çıktıları:** ders kodu düzeyinde katalogdadır. Metni değişen çıktının sürümü artar; eski sınavlar kullandıkları metnin
  kopyasını tuttuğu için raporları değişmez. Bologna çıktıları sınavın 5. adımındaki "Getir" listesinde ilk sırada görünür.
- **Mimari:** kaynaklar `IDersVeriKaynagi` arayüzünün arkasındadır (`ExcelDersVeriKaynagi`, `BolognaWebDersVeriKaynagi`). Yeni bir kaynak
  (örn. resmi Bologna servisi) yalnız yeni bir sınıftır; hoca eşleştirme (`HocaEslestirici`), karşılaştırma ve uygulama aynı kalır.

## Roller ve tanıtım turları

| Rol | Kapsam | Başlıca işler |
|---|---|---|
| Dekanlık | Fakülte | Akademik dönemler, bölümler ve başkanlar, notlandırma yönetmeliği, optik form, tüm raporlar ve işlem kayıtları |
| Bölüm Başkanı | Kendi bölümü | Bölüm kullanıcıları, dersler ve eğitmen ataması, şifre talepleri, gönderilen raporlar (revizyon isteme) |
| Öğretim Elemanı | Kendi dersleri | Sınav sihirbazı, puanlama, öğrenme çıktıları, analiz, dönem değerlendirmesi, yardımcı atama, rapor gönderme |
| Yardımcı Öğretim Elemanı | Atandığı ders | Öğretim elemanının sınav işlemleri; rapor gönderemez, yardımcı atayamaz |

Bir kullanıcı birden çok rol taşıyabilir; üst çubukta çalışma alanları arasında geçer. Her çalışma alanının giriş sayfası ilk açıldığında o rolün
tanıtım turu bir kez gösterilir (tarayıcıda, kullanıcı başına saklanır). Kullanıcı menüsündeki **Turu Başlat** turu yeniden açar.
Tur metinleri tek dosyadadır: `frontend/src/features/tur/turMetinleri.ts` (bilgi kutularıyla aynı yazım kuralları, testle denetlenir).

## Canlıya alma (Render + Neon)

Canlı sistem tek bir Render web servisidir (kök `Dockerfile`: API + derlenmiş arayüz aynı imajda) ve Neon'daki PostgreSQL'e SSL ile bağlanır.
Ayarlar kökteki [`render.yaml`](render.yaml) Blueprint dosyasındadır. Gizli değerler depoya yazılmaz, Render panelinde girilir.

**Gerekenler:** GitHub deposuna erişim, Neon hesabı, Render hesabı. Yapay zeka için isteğe bağlı olarak Google AI Studio anahtarı.

### 1. Neon: veritabanı

1. https://console.neon.tech › **New Project**: ad `sds`, PostgreSQL 16, bölge **AWS Europe Central 1 (Frankfurt)** (Render servisiyle aynı bölge).
2. Proje panosunda **Connect**: veritabanını seçin. **Connection pooling kapalı** (doğrudan bağlantı) dizesini kopyalayın:
   `postgresql://<kullanici>:<sifre>@ep-<...>.eu-central-1.aws.neon.tech/<veritabani>?sslmode=require&channel_binding=require`
   - Bu biçim olduğu gibi kullanılabilir; uygulama açılışta Npgsql biçimine çevirir ve SSL zorunlu kalır.
   - Anahtar=değer biçimi de olur: `Host=ep-<...>.neon.tech;Database=<vt>;Username=<k>;Password=<s>;SSL Mode=Require`.
   - Pooling'li (`-pooler`) adres kullanılmaz: migration'lar açılışta doğrudan bağlantıyla uygulanır.
3. Tablo oluşturmanız gerekmez: API ilk açılışta migration'ları uygular.

### 2. Başlangıç hesaplarını belirleyin

Dekanlık ve bölüm başkanı için e-posta ve geçici şifre seçin (en az 12 karakter, harf ve rakam). Örnek: `printf 'Gecici-%s-7\n' "$(openssl rand -hex 4)"`.
Geçici şifreleri sahiplerine güvenli bir yoldan iletin; ilk girişte değiştirmeleri zorunludur.

### 3. Render: web servisi

1. https://dashboard.render.com › **New** › **Blueprint** › GitHub deposunu bağlayın, dal `main`. Render `render.yaml`'ı okur ve
   `sds` adlı tek bir Docker web servisi önerir (Frankfurt, free plan, sağlık ucu `/api/saglik`).
2. `sync: false` olan değerleri girin (aşağıdaki tablo). `Jwt__Anahtar` Render tarafından rastgele üretilir.
3. **Apply**. İlk derleme 5-10 dakika sürer. Loglarda sırasıyla migration'lar, iki satır `Başlangıç hesabı eklendi: ...` ve `Now listening on` görünür.
4. Deneme: `https://<servis-adı>.onrender.com/api/saglik` → `Healthy` (veritabanı bağlantısını da yoklar). Ana adres giriş ekranını açar.

Render `PORT` değişkenini verir (varsayılan 10000); imaj bu portu dinler, verilmezse 8080'i.

### 4. İlk giriş

1. Dekanlık hesabıyla girin, şifreyi değiştirin. Tanıtım turundan sonra **Akademik Dönemler**'den güncel dönemi açın, fakülte adını (Bölümler sayfası) kontrol edin.
2. Bölüm başkanı hesabıyla girin, şifreyi değiştirin. **Bölüm Kullanıcıları**'ndan öğretim elemanlarını açın, **Bölüm Dersleri**'nden dersleri ekleyip eğitmen atayın.
3. İsterseniz Render › Environment'tan `Tohumlama__*Sifre` değerlerini silin; kullanıcısı olan veritabanında zaten okunmazlar.

### 5. Güncelleme ve yedek

- `render.yaml`'da `autoDeploy: false`: `main`'e gelen değişiklik kendiliğinden yayına çıkmaz. Render › **Manual Deploy** › *Deploy latest commit*.
- Yeni sürüm açılırken migration'ları kendisi uygular. Öncesinde Neon › **Branches** › *Create branch* ile veritabanının anlık kopyasını alın (geri dönüş noktası).

### Canlı ortam değişkenleri

| Değişken | Zorunlu | Değer |
|---|---|---|
| `ConnectionStrings__Varsayilan` | Evet | Neon bağlantı dizesi (`postgresql://...?sslmode=require` ya da anahtar=değer biçimi) |
| `Jwt__Anahtar` | Evet | Render üretir (`generateValue`). Değişirse açık oturumlar düşer |
| `Jwt__Yayinci`, `Jwt__Hedef`, `Jwt__SureDakika` | Hayır | `render.yaml`'da: `sds-api`, `sds-web`, `480` |
| `Tohumlama__DemoVeri` | Hayır | `render.yaml`'da `false`. Canlıda değiştirmeyin |
| `Tohumlama__DekanlikEposta`, `Tohumlama__DekanlikSifre` | İlk açılışta | Dekanlık başlangıç hesabı |
| `Tohumlama__BolumBaskaniEposta`, `Tohumlama__BolumBaskaniSifre` | İlk açılışta | Bilgisayar Mühendisliği bölüm başkanı başlangıç hesabı |
| `YapayZeka__ApiKey` | Hayır | Google AI Studio anahtarı. Boşsa yapay zeka düğmeleri "yapılandırılmadı" der |
| `YapayZeka__Model` | Hayır | Boşsa `gemini-flash-latest` |
| `Bologna__TemelAdres` | Hayır | Boşsa `https://bologna.selcuk.edu.tr` (Bologna sitesinden ders aktarımı) |
| `Bologna__Programlar__<bölüm kimliği>` | Hayır | Bölümün Bologna program kodu; boşsa fakülte ve bölüm adından bulunur |
| `PORT` | Hayır | Render kendisi verir |

### Ücretsiz planın sınırları

- Render free: 15 dakika istek gelmezse servis uyur, sonraki ilk istek yaklaşık bir dakika sürer. 512 MB bellek.
- Neon free: boşta kalan veritabanı uyur, ilk bağlantı birkaç saniye gecikir. Uygulama dosya saklamaz (yüklenen dosyalar işlenip veritabanına yazılır),
  bu yüzden Render'ın kalıcı olmayan diski sorun değildir.
- `sslmode=require` bağlantıyı şifreler ama sunucu sertifikasını doğrulamaz. Sertifika doğrulaması için `sslmode=verify-full` (imajdaki sistem sertifikalarıyla) ilk canlı kurulumda denenecek.

## Yapılandırma

| Değişken | Açıklama |
|---|---|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Veritabanı |
| `ConnectionStrings__Varsayilan` | Yerel `dotnet run` ve canlı (Neon) için; Docker Compose kendisi kurar. Anahtar=değer ya da `postgresql://` biçimi |
| `Jwt__Anahtar` | En az 32 karakter, gizli |
| `Jwt__SureDakika` | Oturum süresi (varsayılan 480) |
| `YapayZeka__ApiKey` | Google Gemini API anahtarı (Google AI Studio). Boşsa yapay zeka düğmeleri "yapılandırılmadı" der, her iş elle yapılabilir |
| `YapayZeka__Model` | Gemini model adı (boşsa `gemini-flash-latest`) |
| `WEB_PORT` | Docker Compose'da uygulamanın portu (varsayılan 80) |
| `Tohumlama__DekanlikEposta`, `Tohumlama__DekanlikSifre`, `Tohumlama__BolumBaskaniEposta`, `Tohumlama__BolumBaskaniSifre` | Temiz kurulumun başlangıç hesapları (yukarıya bakın) |
| `Tohumlama__DemoVeri` | `true` ise boş veritabanına demo hesapları eklenir (yalnız demo betikleri açar; varsayılan `false`) |

Optik form alan konumları, sınav türü kodları, harf notu şeması, ağırlıklar ve eşikler koda gömülü değildir: Yönetim Paneli'nden değiştirilir.
