# İlerleme

Aşamalar için bkz. `CLAUDE.md` › Aşamalar. Her aşama bitince bu dosya güncellenir.

| Aşama | Durum |
|---|---|
| 0. Kurulum ve iskelet | ✅ Tamamlandı |
| 1. Kimlik ve roller | ✅ Tamamlandı |
| 2. Örnek veri üretici + dosya okuyucular | ⏳ Sırada |
| 3–11 | — |

---

## Aşama 0 – Kurulum ve iskelet (`asama-0-kurulum`)

### Yapılanlar
- **Backend** (`backend/Sds.sln`, .NET 8):
  - `Sds.Domain` (bağımlılıksız), `Sds.Application` → Domain, `Sds.Infrastructure` → Application, `Sds.Api` → Application + Infrastructure, `tests/Sds.UnitTests`.
  - Ortak ayarlar `backend/Directory.Build.props`: net8.0, nullable, implicit usings, **uyarılar hata sayılır**.
  - Paketler: Npgsql EF Core 8, ClosedXML, JwtBearer, EF Core Design, Swashbuckle; testte xUnit + FluentAssertions 6.12 (v8 ticari lisanslı olduğu için 6.x'te sabitlendi).
  - `SdsDbContext` (boş, `IEntityTypeConfiguration`'ları otomatik uygular), `AddApplication()` / `AddInfrastructure()` DI uzantıları.
  - `GET /api/saglik`: veritabanı bağlantısını da kontrol eden sağlık ucu. Swagger: `/swagger`. Port 5080.
  - Yerel çalıştırmada kök `.env` dosyası `EnvDosyasi` ile ortam değişkenlerine yüklenir (var olan değişkenleri ezmez); bağlantı dizesi `ConnectionStrings__Varsayilan`.
  - Mimari testler: Domain'in ve Application'ın yasak katmanlara bağımlı olmadığını doğrular (2 test).
- **Frontend** (`frontend/`, Vite 6 + React 18 + TS strict):
  - Tailwind CSS 4 (`@tailwindcss/vite`), tema renkleri `src/index.css` (`vurgu-*` = Selçuk sarısı, `zemin`).
  - TanStack Query + React Router 7; `src/app` (App, router, `AnaLayout`), `src/components/ui/Card`, `src/lib/api.ts` (`apiIstegi`), `src/features/sistem/api.ts` (sağlık sorgusu).
  - `@/` → `src/` takma adı; `/api` → `http://localhost:5080` proxy.
  - Başlangıç sayfası API/veritabanı durumunu gösterir.
- **Altyapı**: `docker-compose.yml` (yalnızca `db`: postgres:16-alpine, healthcheck, kalıcı volume), `.env.example`, `.gitignore`, `.editorconfig`.
- **CI**: `.github/workflows/ci.yml` – backend (restore/build/test) ve frontend (npm ci/lint/build) işleri; `main` ve `asama-*` push'larında ve PR'larda çalışır.

### Bilinen eksikler / notlar
- Henüz migration yok (ilk varlıklar Aşama 1'de gelecek; `dotnet-ef` gerekli).
- Docker Compose'ta `api` ve `web` (nginx) servisleri Aşama 11'de eklenecek.
- Vitest henüz kurulmadı; ilk test edilecek frontend yardımcısı geldiğinde eklenecek.
- React Hook Form, Zod, Recharts ilgili aşamalarda eklenecek.
- npm 12, `esbuild` ve `@tailwindcss/oxide` kurulum betiklerini engelliyor; yerel ikili paketler optional dependency olarak geldiği için build sorunsuz.

### Sonraki adım
Aşama 1 – Kimlik ve roller: `Kullanici` varlığı, ilk migration, JWT giriş, şifre değiştirme / sıfırlama talebi, seed hesaplar, giriş ekranı + layout.

---

## Aşama 1 – Kimlik ve roller (`asama-1-kimlik`)

### Yapılanlar
- **Domain** (`Sds.Domain/Kullanicilar`): `Kullanici` (bayrak enum `Rol`: `Admin`, `OgretimUyesi`; ikisi birlikte = "Admin + Öğretim Üyesi"),
  `SifreSifirlamaTalebi` (Bekleyen → Onaylanan/Reddedilen, işlenmiş talep tekrar işlenemez), `EpostaKurali` (normalleştirme),
  `SifreKurali` (sıfırlama şifresi `e-posta@ öncesi + personel no + *`; yeni şifre ≥ 8 karakter, en az bir harf ve rakam). `IsKuraliHatasi`.
- **Application**: `AuthServisi` (giriş, `ben`, şifre değiştirme, şifremi unuttum), `SifreTalepServisi` (listele/onayla/reddet).
  Veri erişimi arayüz arkasında (`IKullaniciDeposu`, `ISifreTalebiDeposu`, `IBirimIs`); `ISifreHasher`, `ITokenUretici`, `TimeProvider`.
  "Şifremi unuttum" hesabın varlığını sızdırmaz (bilinmeyen/pasif e-posta ve zaten bekleyen talep sessizce yok sayılır).
- **Infrastructure**: EF yapılandırmaları (`kullanicilar` tablosunda e-posta tekil), depolar, ASP.NET Identity `PasswordHasher` (PBKDF2).
  İlk migration: `IlkKimlik`.
- **API**:
  - `POST /api/auth/giris`, `GET /api/auth/ben`, `POST /api/auth/sifre-degistir` (yeni token döner), `POST /api/auth/sifremi-unuttum` (her zaman 204).
  - `GET /api/yonetim/sifre-talepleri?durum=Bekleyen|Onaylanan|Reddedilen`, `POST .../{id}/onayla`, `POST .../{id}/reddet`.
  - JWT (HS256, 8 saat, `Jwt:SureDakika`). Varsayılan ve fallback politika: giriş yapmış **ve** `sifre_degistirmeli` claim'i `true` olmayan kullanıcı
    (yani tüm uçlar varsayılan olarak korumalı). `SifreDegistirmeIzinli` politikası yalnızca `ben` ve `sifre-degistir` için. `Yonetici` politikası Admin rolü ister.
  - Hatalar `ProblemDetails` (Türkçe mesaj `detail` alanında): iş kuralı 400, bulunamadı 404, kimlik 401.
  - Başlangıçta migration'lar uygulanır; kullanıcı tablosu boşsa 3 demo hesabı eklenir (ilk şifre = sıfırlama kuralı, ilk girişte değiştirme zorunlu):

    | Hesap | Rol | İlk şifre |
    |---|---|---|
    | `admin@selcuk.edu.tr` | Admin | `admin10001*` |
    | `yonetici.hoca@selcuk.edu.tr` | Admin + Öğretim Üyesi | `yonetici.hoca10002*` |
    | `hoca@selcuk.edu.tr` | Öğretim Üyesi | `hoca10003*` |
- **Frontend**:
  - Giriş ekranı (solda sarı-siyah degrade panel, sağda form, altta telif satırı), Şifremi Unuttum, Şifre Değiştir (zorunluysa başka sayfaya geçilemez).
  - `OturumProvider` (token `localStorage`'da, sayfa yenilenince `/auth/ben` ile doğrulanır; 401'de otomatik çıkış), rota korumaları
    `OturumGerekli` / `RolGerekli` / `MisafirGerekli`. Rol bazlı yönlendirme: yalnız admin → `/yonetim`, öğretim üyesi → `/dersler`.
  - Üst çubuk: logo, kullanıcı menüsü (baş harf avatarı, ad, unvan, Şifre Değiştir, Çıkış), Admin + Öğretim Üyesi için "Admin Yönetimi" düğmesi.
  - Yönetim paneli iskeleti (sol menü + "Geri Dön") ve **Şifre Sıfırlama** sayfası (Bekleyenler/Onaylananlar/Reddedilenler, Onayla/Reddet, kural bilgi kutusu).
    Diğer menü öğeleri ve ders panosu yer tutucu.
  - Ortak bileşenler: `Button`, `FormAlani`, `Uyari`, `Spinner`, `Toast` (sağ üst), `Logo`. React Hook Form + Zod eklendi.
  - Vitest eklendi (`npm test`, CI'de çalışır): yönlendirme yardımcıları için 4 test.
- **Testler**: backend 37 birim testi (domain kuralları + servisler, sahte depolarla). Ayrıca API curl ile ve arayüz Playwright ile
  uçtan uca denendi (korumalı rota → giriş, hatalı giriş, zorunlu şifre değiştirme, yenilemede oturumun korunması, rol yönlendirmeleri,
  şifremi unuttum → yönetici onayı → kural şifresiyle giriş).

### Bilinen eksikler / notlar
- Refresh token yok (gereksinimde opsiyonel). Token süresi dolunca kullanıcı giriş ekranına düşer.
- Verilmiş token, şifre sıfırlansa veya kullanıcı pasifleştirilse bile süresi dolana kadar geçerli kalır (`ben` ve servisler pasif kullanıcıyı reddeder,
  ama yetki politikası her istekte veritabanına bakmaz). Gerekirse Aşama 10'da güvenlik damgası (security stamp) eklenebilir.
- Giriş denemelerinde hız sınırlama / kilitleme yok (yerel demo).
- Kullanıcı ekleme, yönetici yetkisi verme/alma, pasifleştirme uçları ve sayfaları Aşama 10'da (domain'de `Kullanici` hazır).
- Logo geçici ("S" rozeti); gerçek logo dosyası gelince `components/ui/Logo.tsx` değişecek.
- Breadcrumb ders sayfalarıyla birlikte (Aşama 3) eklenecek.

### Sonraki adım
Aşama 2 – `tools/ornek-veri` sahte veri üretici ve dosya okuyucular (optik parser: ayardan konum, encoding algılama, boş numara;
sınıf listesi ve puan listesi okuyucular) + kapsamlı birim testleri.
