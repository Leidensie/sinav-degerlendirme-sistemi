# İlerleme

Aşamalar için bkz. `CLAUDE.md` › Aşamalar. Her aşama bitince bu dosya güncellenir.

| Aşama | Durum |
|---|---|
| 0. Kurulum ve iskelet | ✅ Tamamlandı |
| 1. Kimlik ve roller | ⏳ Sırada |
| 2–11 | — |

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
