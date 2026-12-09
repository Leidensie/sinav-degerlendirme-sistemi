# SDS – Sınav Değerlendirme Sistemi

Selçuk Üniversitesi için optik okuyucu çıktısından not, harf notu, öğrenme çıktısı analizi ve resmi Excel raporları üreten web sistemi.

- **Backend**: ASP.NET Core 8 Web API, EF Core + PostgreSQL 16, JWT, ClosedXML
- **Frontend**: React 18 + TypeScript + Vite, Tailwind CSS, TanStack Query
- **Altyapı**: Docker Compose (db, api, web/nginx), GitHub Actions

## Belgeler

| Dosya | İçerik |
|---|---|
| [`docs/GEREKSINIMLER.md`](docs/GEREKSINIMLER.md) | Sistemin ne yapması gerektiği: ekranlar, kurallar, hesap tanımları, raporlar |
| [`docs/NASIL-CALISIR.md`](docs/NASIL-CALISIR.md) | Kuralların kodda nasıl uygulandığı: optik okuma, eşleştirme, puan ve yuvarlama, istatistik, dönem hesabı, güvenlik, istek akışı |
| [`docs/VERITABANI.md`](docs/VERITABANI.md) | Tablolar, sütunlar, ilişkiler (mermaid şeması), psql ve DBeaver ile bağlanma, yedek |
| [`docs/KURULUM.md`](docs/KURULUM.md) | Geliştirme makinesinin kurulumu (CachyOS / Arch) |
| [`docs/ILERLEME.md`](docs/ILERLEME.md) | Aşama aşama yapılanlar, bilinen eksikler |
| [`docs/ozet.md`](docs/ozet.md) | Son düzenlemelerin özeti: değişiklikler, bilgi metinleri, temizlik listesi, elle test listesi |

## Hızlı başlangıç (Docker ile tek komut)

Gerekenler: Docker + Docker Compose v2.

```bash
cp .env.example .env
# .env içinde en az şu ikisini değiştirin:
#   POSTGRES_PASSWORD=<güçlü bir şifre>   (ConnectionStrings__Varsayilan satırındaki şifreyle aynı olmalı; o satır yalnız yerel geliştirme içindir)
#   Jwt__Anahtar=<openssl rand -base64 48 çıktısı>
docker compose up --build
```

Hazır olunca: **http://localhost** (port doluysa `.env`'de `WEB_PORT=8080` → http://localhost:8080).

| Servis | Ne yapar |
|---|---|
| `db` | PostgreSQL 16; veriler `sds-db` biriminde kalır (5432 yerel geliştirme için de açık) |
| `api` | ASP.NET Core API; açılışta migration'ları uygular, varsayılan ayarları ve (boş veritabanında) demo hesaplarını ekler. Dışarı açılmaz |
| `web` | nginx: derlenmiş arayüzü sunar, `/api` isteklerini `api`'ye aktarır |

Durdurmak: `docker compose down` (veriler korunur) · Veritabanını da silmek: `docker compose down -v`.

### Demo hesapları

Veritabanı boşken otomatik eklenir (şifre kuralı: e-postanın @ öncesi + personel no + `*`):

| Rol | E-posta | Şifre |
|---|---|---|
| Yönetici | `admin@selcuk.edu.tr` | `admin10001*` |
| Yönetici + Öğretim Üyesi | `yonetici.hoca@selcuk.edu.tr` | `yonetici.hoca10002*` |
| Öğretim Üyesi | `hoca@selcuk.edu.tr` | `hoca10003*` |

Gerçek kurulumda `.env`'de `Tohumlama__DemoHesaplar=false` yapın ve kullanıcıları Yönetim Paneli › Kullanıcı İşlemleri'nden ekleyin.

### Demo verisi

Örnek ders ve sınavları yüklemek için (önkoşul: `curl`, `jq`, .NET 8 SDK – örnek dosyaları üretmek için):

```bash
./demo-veri-hazirla.sh --docker
```

> ⚠️ Betik veritabanını **siler** ve yeniden kurar; silmeden önce `../sds-yedekler/<db>-<tarih>.sql` olarak yedekler.

Kurulan veri (`hoca@selcuk.edu.tr` hesabında, 2026-2027 Güz):
- **BIL301 Veri Yapıları ve Algoritmalar**: çoktan seçmeli Vize (A/B kitapçık, Proje %30, 2 öğrenme çıktısı) ve açık uçlu Final tamamlanmış; analizler hazır.
- **MAT102 Ayrık Matematik**: boş, canlı sınav girişi için. Örnek dosyalar: `tools/ornek-veri/cikti/` (`optik.txt`, `sinif-listesi.xlsx`, `cevap-anahtari.txt`, `proje-notlari.xlsx`, `gano.xlsx` …).

## Demo senaryosu (yaklaşık 10 dakika)

1. **Giriş**: `hoca@selcuk.edu.tr` / `hoca10003*` → ders panosu (BIL301, MAT102).
2. **Hazır analiz**: BIL301 › Vize › *Analiz Raporu*: kartlar, puan ve harf dağılımı, öğrenme çıktıları, soru başarıları, şık dağılımı, öğrenci incelemesi,
   *Yapay Zeka Yorumu* kartı ("Yakında"). **Excel İndir** ve **Resmi Form (TF-BM-SBA-01)** düğmeleri.
3. **Canlı sınav girişi**: MAT102 › Vize › Sihirbaz (çoktan seçmeli):
   1. Dosyalar: `optik.txt` + `sinif-listesi.xlsx`
   2. Cevap anahtarı: "Optikten Seç" (000000000 satırları), 25 soru × 4 puan
   3. Eşleştirme: önerileri onayla
   4. Not düzenleme: istenirse `proje-notlari.xlsx` ile Proje %30
   5. Öğrenme çıktıları: B kitapçığını `cevap-anahtari.txt`'teki eşlemeyle eşleştir, çıktıları yaz → Tamamla → Analiz.
4. **Dönem değerlendirme**: BIL301 › Dönem Değerlendirme: ağırlıklı ortalama, harf notu, Geçti/Şartlı/Kaldı; `gano.xlsx` yükle; **Excel İndir** (4 sayfa).
5. **Yönetim paneli**: çıkış yapıp `admin@selcuk.edu.tr` / `admin10001*`:
   - Kullanıcı İşlemleri: öğretim üyesi ekle (ilk şifre gösterilir), yönetici yetkisi, pasifleştirme, ders eğitmeni atama.
   - Notlandırma Yönetmeliği: harf alt sınırları, not ölçeği önizlemesi, ağırlıklar, geçme eşiği. Kaydettikten sonra BIL301 dönem sayfasında "kurallar değişti" uyarısı.
   - Optik Form Ayarları: alan konumları ve renkli canlı önizleme; "Kendi .txt dosyanla dene" ile `optik.txt`.
   - Şifre Sıfırlama: girişteki "Şifremi unuttum" talebi burada onaylanır.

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

CI (GitHub Actions) her PR'da aynı adımları ve Docker imajlarının derlenmesini çalıştırır.

### Proje yapısı

```
backend/   Sds.Domain (saf iş kuralları) · Sds.Application (servisler) · Sds.Infrastructure (EF Core, Excel) · Sds.Api · tests/
frontend/  src/features/<özellik> · src/components/ui · src/lib
tools/ornek-veri/   sahte test verisi üretici
docs/      gereksinimler, nasıl çalışır, veritabanı, kurulum, ilerleme, özet
```

## Yapılandırma

| Değişken | Açıklama |
|---|---|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Veritabanı |
| `ConnectionStrings__Varsayilan` | Yalnız yerel `dotnet run` için (Docker'da compose kendisi kurar) |
| `Jwt__Anahtar` | En az 32 karakter, gizli |
| `Jwt__SureDakika` | Oturum süresi (varsayılan 480) |
| `YapayZeka__ApiUrl`, `YapayZeka__ApiKey` | Yapay zeka servisi (henüz yok; boş kalınca kart "Yakında" görünür) |
| `WEB_PORT` | Docker'da web portu (varsayılan 80) |
| `Tohumlama__DemoHesaplar` | Boş veritabanında demo hesapları (varsayılan `true`) |

Optik form alan konumları, sınav türü kodları, harf notu şeması, ağırlıklar ve eşikler koda gömülü değildir: Yönetim Paneli'nden değiştirilir.
