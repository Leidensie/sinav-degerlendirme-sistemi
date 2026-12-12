# CLAUDE.md – SDS (Sınav Değerlendirme Sistemi)

Bu dosya Claude Code'un bu repoda nasıl çalışacağını anlatır. **Her oturumda önce bunu, sonra `docs/GEREKSINIMLER.md`'yi oku.**
İlerleme `docs/ILERLEME.md`'de tutulur; bir aşama bitince orayı güncelle.

## Proje özeti
Selçuk Üniversitesi için optik okuyucu çıktısından not, harf notu, öğrenme çıktısı analizi ve resmi Excel raporları üreten web sistemi.
Mevcut sistem sıfırdan yeniden yazılıyor. Tek geliştirici, yerel demo (Docker Compose). Ayrıntılar: `docs/GEREKSINIMLER.md`.

## Teknoloji
- Backend: ASP.NET Core 8 Web API, EF Core + Npgsql (PostgreSQL 16), JWT, ClosedXML, xUnit + FluentAssertions
- Frontend: React 18 + TypeScript + Vite, Tailwind CSS, TanStack Query, React Router, React Hook Form + Zod, Recharts
- Altyapı: tek Docker imajı (API derlenmiş arayüzü `wwwroot`'tan sunar), Docker Compose (db + uygulama), Render + Neon (canlı), GitHub Actions

## Klasör yapısı
```
/backend
  Sds.sln
  src/Sds.Domain/          # Varlıklar, enum'lar, saf iş kuralları (bağımlılıksız)
  src/Sds.Application/     # Servisler, arayüzler, DTO'lar; özellik klasörleri:
      Auth/ Kullanicilar/ Dersler/ Sinavlar/ Optik/ SinifListesi/ Eslestirme/
      Puanlama/ OgrenmeCiktilari/ Analiz/ Raporlama/ Ayarlar/ YapayZeka/
  src/Sds.Infrastructure/  # EF Core DbContext, migration'lar, ClosedXML okuyucu/yazıcılar, dosya okuma
  src/Sds.Api/             # Controller'lar, auth/policy, Program.cs, seed
  tests/Sds.UnitTests/     # Parser, puanlama, eşleştirme, hesaplama testleri
  tests/Sds.IntegrationTests/  # (opsiyonel) API + Testcontainers/PostgreSQL
/frontend
  src/app/                 # router, layout, providers
  src/features/            # auth, dersler, sinav-sihirbazi, coktan-secmeli, acik-uclu,
                           # raporlar, donem, admin, yapay-zeka
  src/components/ui/       # Button, Card, Modal, Stepper, DataTable, Toast ...
  src/lib/                 # api istemcisi, yardımcılar
/tools/ornek-veri          # Sahte test verisi üretici (xlsx + txt)
/docs                      # GEREKSINIMLER.md, ILERLEME.md, KURULUM.md
docker-compose.yml
```

## Modülerlik kuralları (önemli)
- **Domain** başka katmana bağımlı olmaz. Not hesabı, harf notu, geçme kuralı, istatistikler **saf fonksiyon** olarak Domain/Application'da durur ve birim testlidir.
- Dış formatlar arayüz arkasında: `IOptikParser`, `ISinifListesiOkuyucu`, `IPuanListesiOkuyucu`, `IRaporOlusturucu` (her Excel çıktısı ayrı sınıf), `IOgrenmeCiktisiKaynagi`, `IYapayZekaServisi`.
  Format değişince yalnızca o sınıf veya ayar değişir.
- Optik alan konumları **asla koda gömülmez**; `SistemAyari`ndan okunur.
- Ders erişim yetkisi tek bir authorization handler'da (`DersErisimHandler`) kontrol edilir.
- Hesaplamada kullanılan kurallar sınav/dönem kaydına **snapshot** olarak yazılır (arşiv tutarlılığı).
- Frontend'de her özellik kendi klasöründe; API çağrıları `features/*/api.ts` içinde TanStack Query hook'ları olarak.
- Sihirbazın 5 adımı ayrı bileşenler; ortak `Stepper` ve `NotDuzenlemeTablosu`, `OgrenmeCiktilariAdimi` iki sınav türünde yeniden kullanılır.

## Kod stili
- Alan ve iş terimleri Türkçe olabilir (Sinav, OgrenciNo, HamPuan). Teknik terimler İngilizce kalabilir (Controller, Repository). Dosya adlarında Türkçe karakter kullanma.
- Kullanıcıya görünen tüm metinler Türkçe ve Türkçe karakterli.
- C#: nullable açık, `async` uçtan uca, controller'lar ince (iş mantığı serviste).
- TS: `strict: true`, `any` yok.

## Çalışma kuralları
1. Aşamalara göre ilerle (aşağıda). Her aşama ayrı branch (`asama-N-kisa-ad`), bitince main'e merge.
2. Küçük, anlamlı commit'ler at. Mesajlar Türkçe, Conventional Commits biçiminde: `feat(optik): kitapçık alanı ayardan okunuyor`.
3. **Commit öncesi**: `dotnet build` + `dotnet test` ve `npm run build` + `npm run lint` geçmeli. Kırık kodu commit'leme.
4. Yeni iş kuralı = önce test, sonra kod (özellikle Optik, Eslestirme, Puanlama, Analiz).
5. `[AÇIK]` işaretli konularda dokümandaki varsayılanla devam et ve ayarlanabilir yap; kullanıcıya sor, kendi kafana göre kural uydurma.
6. Gizli bilgileri (JWT anahtarı, DB şifresi) commit'leme: `.env` kullan, `.env.example` commit'le.
7. Push etmeden ve main'e merge etmeden önce kullanıcıya özet ver ve onay al.
   **İstisna:** Aşama PR'ı merge edildikten sonra, **yalnızca `docs/` altındaki dosyaları** değiştiren commit'ler main'e onay sormadan push edilebilir
   (örn. ILERLEME.md / ozet.md'ye teslim sonucu). `docs/` dışında tek bir dosya bile değişiyorsa (CLAUDE.md dahil) normal kural geçerlidir.
8. Bir aşama bitince `docs/ILERLEME.md`'yi güncelle: yapılanlar, bilinen eksikler, sonraki adım.

## Komutlar
```bash
docker compose up -d db                       # sadece veritabanı
cd backend && dotnet run --project src/Sds.Api   # API: http://localhost:5080 (Swagger: /swagger)
cd backend && dotnet test
cd frontend && npm install && npm run dev        # http://localhost:5173 (/api → 5080 proxy)
docker compose up --build                     # hepsi birlikte (temiz kurulum, .env'de başlangıç hesapları): http://localhost
cd backend && dotnet ef migrations add <Ad> -p src/Sds.Infrastructure -s src/Sds.Api
```

## Aşamalar
0. **Kurulum ve iskelet**: solution + projeler, Vite projesi, docker-compose (Postgres), CI iskeleti, `.editorconfig`, `.gitignore`, `ILERLEME.md`.
1. **Kimlik ve roller**: Kullanici, JWT giriş, ilk girişte şifre değiştirme, şifre sıfırlama talebi, rol bazlı yönlendirme, seed hesaplar, giriş ekranı + layout.
2. **Örnek veri üretici** (`tools/ornek-veri`) + **dosya okuyucular**: optik parser (ayardan konum, encoding algılama, boş numara), sınıf listesi ve puan listesi okuyucular, kapsamlı birim testleri.
3. **Dersler**: akademik yıl/dönem, ders panosu, yeni ders, ders sayfası (4 kart), eğitmen yetkisi.
4. **Çoktan seçmeli sihirbaz 1–3**: dosya yükleme, cevap anahtarı (3 giriş yolu, çoklu kitapçık, dinamik puan, çoklu doğru), veri eşleştirme.
5. **Puanlama + Not düzenleme** (ortak bileşen): ham puan, adlı ek not kalemleri (ek puan / ağırlıklı not, ayrı sütunlar, Excel yükleme), elle düzeltme, özet istatistik, Excel'e aktar.
6. **Öğrenme çıktıları + kitapçık soru eşleştirme** ve **Sınav Analiz Raporu** (grafikler, öğrenci incelemesi, yazdır). GEREKSINIMLER 7.6'daki hesap tanımlarına birebir uy; önce elle hesaplanmış örnekle test yaz.
7. **Açık uçlu sihirbaz** ve açık uçlu analiz.
8. **Dönem değerlendirme**: ağırlıklı ortalama, bütünleme kuralı, harf notu, Geçti/Şartlı/Kaldı durumu ve GANO yükleme, filtreli liste, dönem raporu.
9. **Excel raporları**: TF-BM-SBA-01 (Analiz / Liste / İOK Kağıt), dönem Excel'i (4 sayfa).
10. **Yönetim paneli**: kullanıcı işlemleri, şifre talepleri, notlandırma yönetmeliği (şema + snapshot), optik form ayarları (canlı önizleme).
11. **Yapay zeka yer tutucusu**, Docker ile tam paketleme (nginx), CI, demo senaryosunun uçtan uca denenmesi, README.
