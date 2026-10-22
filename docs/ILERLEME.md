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
  - Başlangıçta migration'lar uygulanır; kullanıcı tablosu boşsa 3 demo hesabı eklenir (`Tohumlama:DemoHesaplar=false` ile kapatılabilir).
    **Demo hesaplarında ilk girişte şifre değiştirme zorunlu değildir**; yöneticinin eklediği kullanıcılarda ve şifresi sıfırlananlarda zorunludur.

    | Hesap | Rol | Şifre |
    |---|---|---|
    | `admin@selcuk.edu.tr` | Admin | `admin10001*` |
    | `yonetici.hoca@selcuk.edu.tr` | Admin + Öğretim Üyesi | `yonetici.hoca10002*` |
    | `hoca@selcuk.edu.tr` | Öğretim Üyesi | `hoca10003*` |

    Şifreler sıfırlama kuralıyla aynıdır (e-posta @ öncesi + personel no + `*`). Demo hesaplarını ilk hâline döndürmek için:
    `docker compose exec db psql -U sds -d sds -c 'TRUNCATE kullanicilar, giris_denemeleri CASCADE'` ve API'yi yeniden başlatın.
  - **Oturum geçersizleştirme**: `Kullanici.GuvenlikDamgasi` token'a `damga` claim'i olarak yazılır; her istekte (`JwtBearerEvents.OnTokenValidated`)
    veritabanındaki damga ve `Aktif` ile karşılaştırılır. Şifre değişince, sıfırlanınca ya da hesap pasifleşince damga yenilenir ve önceki
    tüm token'lar 401 alır (şifreyi değiştiren oturum yanıtta yeni token alır).
  - **Giriş kilidi**: aynı e-posta için art arda 5 hatalı denemeden sonra giriş 5 dakika engellenir (HTTP 429 + `Retry-After`).
    Kilitliyken doğru şifre de reddedilir. Hatalı denemede kalan hak söylenir ("Kalan deneme hakkınız: 3."). Sayaç `giris_denemeleri`
    tablosunda e-posta başına tutulur, kayıtlı olmayan e-postalar için de aynı davranır (hesabın varlığı belli olmaz);
    başarılı girişte silinir, kilit dolunca sıfırdan başlar. Kural `GirisKilidiKurali.Varsayilan`'da (5 deneme / 5 dakika).
- **Frontend**:
  - Giriş ekranı (solda sarı-siyah degrade panel, sağda form, altta telif satırı), Şifremi Unuttum, Şifre Değiştir (zorunluysa başka sayfaya geçilemez).
  - `OturumProvider` (token `localStorage`'da, sayfa yenilenince `/auth/ben` ile doğrulanır; 401'de otomatik çıkış), rota korumaları
    `OturumGerekli` / `RolGerekli` / `MisafirGerekli`. Rol bazlı yönlendirme: yalnız admin → `/yonetim`, öğretim üyesi → `/dersler`.
  - Üst çubuk: logo, kullanıcı menüsü (baş harf avatarı, ad, unvan, Şifre Değiştir, Çıkış), Admin + Öğretim Üyesi için "Admin Yönetimi" düğmesi.
  - Yönetim paneli iskeleti (sol menü + "Geri Dön") ve **Şifre Sıfırlama** sayfası (Bekleyenler/Onaylananlar/Reddedilenler, Onayla/Reddet, kural bilgi kutusu).
    Diğer menü öğeleri ve ders panosu yer tutucu.
  - Ortak bileşenler: `Button`, `FormAlani`, `Uyari`, `Spinner`, `Toast` (sağ üst), `Logo`. React Hook Form + Zod eklendi.
  - Vitest eklendi (`npm test`, CI'de çalışır): yönlendirme yardımcıları için 4 test.
- **Testler**:
  - `tests/Sds.UnitTests`: 50 birim testi (domain kuralları, giriş kilidi, güvenlik damgası, servisler; sahte depolarla, veritabanı yok).
  - `tests/Sds.IntegrationTests`: 11 API testi (`WebApplicationFactory` + **Testcontainers**). Her `dotnet test` çalıştırmasında ayrı,
    geçici bir PostgreSQL kapsayıcısı (`sds_test`) açılır ve sonunda silinir; geliştirme veritabanına dokunulmaz (bunu doğrulayan bir test de var).
    Her test boş veritabanıyla başlar, kendi verisini kurar, bitince tablolar boşaltılır. Saat testte ileri sarılabilir (kilit süresi testi).
    **`dotnet test` için Docker çalışıyor olmalı** (GitHub Actions'ın ubuntu runner'ında Docker hazır).
  - Arayüz ayrıca Playwright ile ayrı bir `sds_e2e` veritabanına karşı uçtan uca denendi (iş bitince silindi).

### Bilinen eksikler / notlar
- Refresh token yok (gereksinimde opsiyonel). Token süresi dolunca kullanıcı giriş ekranına düşer.
- Güvenlik damgası kontrolü her kimlikli istekte bir birincil anahtar sorgusu yapar (demo ölçeğinde sorun değil; gerekirse kısa süreli önbellek eklenebilir).
- Giriş kilidi e-posta başınadır, IP bazlı sınırlama yok. Kilit sayacında eş zamanlı isteklerde yarış olabilir (demo için kabul edildi).
- Kilit eşikleri şimdilik kodda sabit (`GirisKilidiKurali.Varsayilan`); istenirse Aşama 10'da `SistemAyari`'na taşınabilir.
- Kullanıcı ekleme, yönetici yetkisi verme/alma, pasifleştirme uçları ve sayfaları Aşama 10'da (domain'de `Kullanici` hazır).
- Logo geçici ("S" rozeti); gerçek logo dosyası gelince `components/ui/Logo.tsx` değişecek.
- Breadcrumb ders sayfalarıyla birlikte (Aşama 3) eklenecek.

### Sonraki adım
Aşama 2 – `tools/ornek-veri` sahte veri üretici ve dosya okuyucular (optik parser: ayardan konum, encoding algılama, boş numara;
sınıf listesi ve puan listesi okuyucular) + kapsamlı birim testleri.
