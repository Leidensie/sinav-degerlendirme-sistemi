# İlerleme

Aşamalar için bkz. `CLAUDE.md` › Aşamalar. Her aşama bitince bu dosya güncellenir.

| Aşama | Durum |
|---|---|
| 0. Kurulum ve iskelet | ✅ Tamamlandı |
| 1. Kimlik ve roller | ✅ Tamamlandı |
| 2. Örnek veri üretici + dosya okuyucular | ✅ Tamamlandı |
| 3. Dersler | ✅ Tamamlandı |
| 4. Çoktan seçmeli sihirbaz 1–3 | ✅ Tamamlandı |
| 5. Puanlama + Not düzenleme | ✅ Tamamlandı |
| 6. Öğrenme çıktıları + analiz raporu | ✅ Tamamlandı |
| Ara iş: gerçek veri uyarlaması | ✅ Tamamlandı (PR #8) |
| 7. Açık uçlu sihirbaz + analiz | ✅ Tamamlandı (PR #9) |
| 8. Dönem değerlendirme | ✅ Tamamlandı (PR #10) |
| 9. Excel raporları | ✅ Tamamlandı (PR #11) |
| 10–11 | — |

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

---

## Aşama 2 – Örnek veri üretici + dosya okuyucular (`asama-2-dosya-okuyucular`)

✅ Tamamlandı: PR #3 ile 2026-10-23'te main'e merge edildi (`ba05c97`), CI yeşil.

### Yapılanlar
- **Domain**:
  - `Optik/OptikFormatAyari` + `AlanAraligi` (0 tabanlı, bitiş dahil). Varsayılan: no 0–8, sınav türü 9, ad 10–30, kitapçık 31, cevaplar 32'den satır sonuna.
    `Dogrula()`: negatif başlangıç, ters aralık ve **çakışan alanlar** (cevap alanı dahil) reddedilir. `SabitSoruSayisi` (cevap bitişi verilmişse).
  - `Optik/CevapKurali`: A–E geçerli, küçük harf büyür, diğer her şey (boşluk, `*` …) boş = `-`.
  - `Ogrenciler/OgrenciNoKurali` (boş numara tespiti, geçici numara `BOS-01`, yalnız rakam kontrolü, baştaki sıfırlar korunur) ve `AdSoyadKurali`.
- **Application** (sözleşmeler): `IOptikParser`, `ISinifListesiOkuyucu`, `IPuanListesiOkuyucu`; sonuçlar her zaman `Hatalar` / `Uyarilar`
  listesi (`DosyaMesaji`: satır no + Türkçe mesaj) döner, bozuk dosyada istisna fırlatılmaz. `BaslikMetni` (Türkçe harf/noktalama sadeleştirme),
  `BaslikEslemeAyari` (`[AÇIK]` OBİS başlık adları, öncelik sıralı), `PuanListesiSecenekleri` (`SinavPuani`, `EkNot`, `Gano` hazır ayarları).
- **Infrastructure/Dosyalar** (DI'a kayıtlı):
  - `OptikParser`: konumlar yalnızca verilen ayardan; önce kodlama çözülür, sonra karakter indisiyle kesilir. `MetinKodlamasi`: BOM (UTF-8/UTF-16) → katı UTF-8 → Windows-1254.
    Boş satırlar atlanır (satır no dosyadaki gerçek satırdır), CRLF/LF/CR. Soru sayısı en uzun cevaptan önerilir, kısa satırlar `-` ile tamamlanır.
    Kısa satır → satır numaralı hata (diğer satırlar okunur). Uyarılar: "N adet numarası boş kayıt tespit edildi ve otomatik olarak tanımlandı.",
    geçersiz karakterli numara, aynı numara iki kez, boş kitapçık, boş ad. Cevap anahtarı satırı ayıklanmaz (hoca adım 2'de seçer).
  - Excel okuma biçimden bağımsız: dosya imzasına göre `.xlsx` ClosedXML ile, eski `.xls` (Excel 97-2003) ExcelDataReader ile
    ortak bir ara tabloya (`TabloSayfasi`) yüklenir; iki okuyucu da yalnızca bu tabloyla çalışır (sınıf listesi, puan listesi, ek not, GANO hepsi `.xls` okur).
  - Tekrarlanan numara (`TekrarDenetimi`): ad da aynıysa (boşluk ve Türkçe büyük/küçük harf farkı yok sayılır, `AdSoyadKurali.AyniMi`) tek kayıt + uyarı;
    ad farklıysa çakışan iki satır numarasıyla hata ve o numaralı kayıtların hiçbiri alınmaz. Puan listelerinde ad aynı ama değer farklıysa da hata.
  - `SinifListesiOkuyucu`: tüm sayfalarda ilk 15 satırda başlık arar; "Öğrenci No/Numara(sı)" "No"dan önce gelir (OBİS'te "No" sıra numarası olabilir).
    Ad + Soyad birleştirilir; boş satırlar ve altbilgi atlanır; sayı hücresindeki numara `000000000` biçimine göre sıfırla doldurulur, bilimsel gösterime dönmez; formül hücresinin değeri okunur.
    Boş/geçersiz numara satır numaralı hata, adı boş öğrenci uyarı.
  - `PuanListesiOkuyucu`: değer sütunu önce tam adla (`SINAVNOTU`, `PUAN`, `NOT`, `TOPLAM` …), yoksa başlığında `PUAN`/`NOT` geçen **tek** sütun; bulunamazsa ya da birden fazla aday varsa
    `SutunSecimiGerekli` + `Sutunlar` döner, `DegerSutunu` ile tekrar okunur. Soru sütunları `S1..Sn`, `1..n`, `Soru 1` …; 1'den kesintisiz değilse hata.
    Soru puanı varsa puan = soru toplamı, dosyadaki toplam uyuşmazsa uyarı. "72,5" ve "72.5" kabul; boş, `G`, `Girmedi`, `-` = girmedi (`null`). Aralık dışı (GANO 0–4, negatif) hata.
- **`tools/ornek-veri`** (`Sds.OrnekVeri`, çözüme ekli, CI'de derlenir): tohumlu sahte veri üretici + `oku` komutu (README'de).
  Eski biçim `sinif-listesi-eski.xls` de üretilir (NPOI; 2.8+ ek EULA istediği için Apache-2.0 lisanslı 2.7.6'da sabit, yalnızca bu araçta kullanılır). Üretilen dosyalar ve özel durumlar için `tools/ornek-veri/README.md`, çıktıdaki `OZET.md`.
- GEREKSINIMLER §7.1'deki örnek optik satırı varsayılan ayara uyacak şekilde düzeltildi (`2333010141AHMET YILMAZ         AAAEEEABCDD...`), bir testle bağlandı.
- **Testler**: birim testi 50 → 176 (domain kuralları, parser, kodlamalar, iki okuyucu, üreticinin dosyalarının gerçek okuyucularla gidiş-dönüşü). Entegrasyon 11 (değişmedi).

### Bilinen eksikler / notlar
- Optik format ayarı henüz veritabanında değil: okuyucular ayarı parametre olarak alıyor; `SistemAyari` tablosu ve yükleme ucu Aşama 4'te, yönetim sayfası Aşama 10'da.
- Henüz API ucu ve arayüz yok (dosya yükleme Aşama 4'te). Elle deneme `tools/ornek-veri` içindeki `oku` komutuyla.
- `[AÇIK]` OBİS başlık adları `BaslikEslemeAyari.Varsayilan`'da; gerçek dosya gelince güncellenecek.
- Girmedi işaretleri (`G`, `GR`, `GM`, `Girmedi`, `-`) varsayımdır (kullanıcı şimdilik uygun buldu).
- `.xls`'te formüllü hücrelerin yalnızca kayıtlı (önbellek) değeri okunur; `.xlsx`'te ClosedXML formülü yeniden hesaplar.
- Optik dosyasındaki tekrarlanan numara yalnızca uyarıdır (liste kuralı optik için uygulanmadı; eşleştirme adımında ele alınacak).

### Sonraki adım
Aşama 3 – Dersler: akademik yıl/dönem, ders panosu, yeni ders, ders sayfası (4 kart), `DersErisimHandler`.

---

## Aşama 3 – Dersler (`asama-3-dersler`)

✅ Tamamlandı: PR #4 ile 2026-10-23'te main'e merge edildi (`4942ad8`), CI yeşil.

### Yapılanlar
- **Domain** (`Sds.Domain/Dersler`):
  - `AkademikYil` ("2026-2027"; ikinci yıl = ilki + 1, 1900 ve sonrası), `Donem` (Güz/Bahar), `AkademikDonem` (Yil + Donem tekil, ilk ders eklenirken oluşur).
  - `AkademikTakvimKurali.Varsayilan`: akademik yıl ve Güz Eylül'de, Bahar Şubat'ta başlar (Eylül–Ocak Güz, Şubat–Ağustos Bahar).
    Yıl seçicide güncel yıl + önceki 4 yıl + kullanıcının ders kaydı olan tüm yıllar (yeniden eskiye). Güncel yıl Türkiye saatiyle (UTC+3) hesaplanır.
  - `DersKodu`: Türkçe harfler ASCII karşılığına iner ve büyük harfe çevrilir (ı/i/İ → I, ş → S, ğ → G, ü → U, ö → O, ç → C); `bil301`, `BİL301`, `BIL301` aynı koddur.
    Boşluklar sadeleşir; 2–20 karakter, harf/rakam/boşluk/`-`; yalnızca rakamdan oluşan kodlar (`3301258`) da geçerli.
  - `Ders` (kod, ad ≤ 200, akademik dönem, opsiyonel `OgretimTuru` NÖ/İÖ/NÖ+İÖ ve sınıf 1–6, oluşturan, tarih) + `DersEgitmen`. Oluşturan kişi eğitmen olur; aynı eğitmen iki kez eklenmez.
  - `Ders.Guncelle`: ad, öğretim türü ve sınıf düzenlenir (aynı kurallarla); kod ve akademik dönem değişmez.
  - `SinavTuru` (Vize/Final/Bütünleme) ve `DonemDegerlendirmeKurali`: Vize + Final ya da Vize + Bütünleme girilmeden açılmaz.
  - `DersSilmeKurali`: ders yalnızca hiç sınav kaydı yoksa silinebilir ("Bu derste sınav kaydı (Vize) olduğu için ders silinemez. Önce sınavları silin.").
- **Application**: `DersServisi` (yıl seçenekleri, yıla göre derslerim, yeni ders, ders detayı, düzenleme, silme, `ErisebilirMiAsync`); `IDersDeposu`, `IAkademikDonemDeposu`,
  `IDersSinavSorgusu` (derste hangi sınav türleri girilmiş; kart durumları, dönem değerlendirme ve silme kuralı buradan beslenir).
  **Bir dönemde aynı kodla tek ders** olur; ikinci kez açılmak istenirse Türkçe hata ("… kodlu bir ders zaten var. … sistem yöneticisinden eğitmen olarak eklenmenizi isteyin.").
- **Infrastructure**: `akademik_donemler`, `dersler` (dönem + kod tekil), `ders_egitmenleri` tabloları, migration `Dersler`. Tekillik ihlali (eş zamanlı iki istek) 500 yerine 400 + Türkçe mesaj.
  Migration `DersKoduAscii`: eski biçimle (`BİL301`) kaydedilmiş kodları ASCII'ye çevirir; aynı dönemde dönüşünce çakışacak satır olduğu gibi bırakılır (migration başarısız olmaz).
  `GeciciDersSinavSorgusu`: sınav varlığı gelene kadar her ders için boş liste döner (Aşama 4'te gerçek sorguyla değişecek).
- **API**:
  - `GET /api/akademik-yillar`, `GET /api/dersler?yil=2026-2027`, `POST /api/dersler` (201), `GET /api/dersler/{dersId}` (`silinebilir` alanıyla),
    `PUT /api/dersler/{dersId}` (ad, öğretim türü, sınıf), `DELETE /api/dersler/{dersId}` (204; sınav varsa 400).
  - `OgretimUyesi` politikası (yalnız admin bu uçlara 403 alır). `DersErisimi` politikası + **`DersErisimHandler`**: rotadaki `{dersId}` dersinin eğitmeni olmak gerekir;
    ders erişim kontrolünün yapıldığı tek yer. Başkasının dersi ve olmayan ders aynı şekilde 403 (dersin varlığı belli olmaz). Sınav uçları Aşama 4'te aynı handler'ı kullanacak.
- **Frontend**:
  - **Ders panosu** (`/dersler`): akademik yıl seçici (adres çubuğunda `?yil=`, güncel yıl varsayılan, geçmiş yılda bilgi kutusu), Güz/Bahar bölümlerinde ders kartları
    (kod, ad, NÖ+İÖ / sınıf etiketleri), boş durum, **Yeni Ders Ekle** penceresi (kod, ad, dönem, öğretim türü, sınıf; her açılışta tamamen boş, örnek metin ve varsayılan seçim yok,
    dönem seçimi zorunlu; Zod doğrulaması, sunucu hatası pencerede).
  - **Ders sayfası** (`/dersler/:dersId`): breadcrumb, başlık (yıl/dönem/öğretim türü/sınıf/eğitmenler), **Dersi Düzenle** (kod ve dönem salt okunur) ve
    **Dersi Sil** (onay penceresi; sınav kaydı varsa düğme pasif, silinince dersin yılındaki panoya dönülür), 4 kart: Vize, Final, Bütünleme (⋮ menü: Yeni Sınav Girişi,
    Sınavı Düzenle, Analiz; sınav yokken son ikisi pasif ve nedeni yazılı) ve Dönem Değerlendirme (kapalı, nedeni yazılı). Yeni Sınav Girişi önce
    **Çoktan Seçmeli / Açık Uçlu** sorar ve `/dersler/:dersId/:tur/yeni?format=…` yer tutucu sayfasına gider (sihirbazlar Aşama 4 ve 7'de).
  - Erişim yoksa: "Ders bulunamadı ya da bu derse erişim yetkiniz yok."
  - Ortak bileşenler: `Modal`, `SecimAlani`, `Breadcrumb`, `AcilirMenu`, `useDisariTiklama` (kullanıcı menüsü de bunu kullanıyor).
  - Düzeltme (Aşama 1'den): elle "Çıkış Yap"tan sonra aynı sekmede giren başka kullanıcı öncekinin son sayfasına yönlenmiyor (oturum süresi dolunca dönüş korunuyor).
- **Testler**: birim 176 → 249 (akademik yıl/takvim, ASCII ders kodu, ders/eğitmen, düzenleme, silme kuralı, dönem değerlendirme kuralı, ders servisi), entegrasyon 11 → 21
  (ders uçları, yetki, tekrar eden kod, Türkçe/ASCII aynı kod, düzenleme, silme, başkasının düzenleyememesi/silememesi, geçersiz istek, yıl seçici),
  Vitest 4 → 13 (form şemaları, boş başlayan yeni ders formu, ASCII kod, dönem gruplama, yıl seçenekleri, sınav türü yolları). `DersKoduAscii` migration'ı çakışan kodlu örnek veride elle denendi.
  Arayüz ayrıca Playwright ile ayrı bir `sds_e2e` veritabanında uçtan uca denendi (iş bitince silindi).

### Bilinen eksikler / notlar
- Ders kodu ve dönemi değiştirilemez (yanlış girildiyse ders silinip yeniden açılır; sınav girildikten sonra bu da mümkün değil).
- Silme, dersin herhangi bir eğitmenine açık (birden fazla eğitmen varsa biri silebilir).
- Derse eğitmen ekleme/çıkarma arayüzü ve ucu Aşama 10'da (domain'de `Ders.EgitmenEkle` hazır).
- Sınav kaydı henüz yok: kartlarda hep "Henüz sınav girişi yapılmadı", Sınavı Düzenle / Analiz pasif, Dönem Değerlendirme kapalı, her ders silinebilir. Sınav varlığı Aşama 4'te.
- Takvim ayları (Eylül/Şubat) ve gösterilen geçmiş yıl sayısı (4) kodda sabit (`AkademikTakvimKurali.Varsayilan`); istenirse `SistemAyari`'na taşınabilir.
- Gelecek akademik yıl seçicide yok (yeni yıla geçiş Eylül'de kendiliğinden olur).

### Sonraki adım
Aşama 4 – Çoktan seçmeli sihirbaz 1–3: `Sinav` varlığı (taslak, sihirbaz adımı), `SistemAyari` (optik format), dosya yükleme, cevap anahtarı, veri eşleştirme.

---

## Aşama 4 – Çoktan seçmeli sihirbaz 1–3 (`asama-4-cs-sihirbaz-1-3`)

✅ Tamamlandı: PR #5 ile 2026-10-24'te main'e merge edildi (`52e919b`), CI yeşil (PR ve merge sonrası main).

### Kararlar (kullanıcıyla netleşti, GEREKSINIMLER'e işlendi)
- Optik dosyasında hatalı satır: dosya kabul edilir, satırlar listelenir; hatalı satırlar 3. adımda da gösterilir.
- Sınav türü alanı uyuşmuyorsa uyarı, engel yok. `[AÇIK]` kodlar: 1 Vize, 2 Final, 3 Bütünleme (ayar).
- Kitapçık: tek kitapçıkta herkes A; çoklu kitapçıkta boş/tanımsız kayıt 3. adımda elle seçilir, seçilmeden adım tamamlanmaz.
- Yuvarlama: soru puanı ondalıklı; sınav puanı ve dönem ortalaması tam sayıya yarım yukarı; tek fonksiyon `PuanYuvarlama`.
- Taslak sınav da "sınav kaydı"dır (dersin silinmesini engeller) ama dönem değerlendirmesini açmaz (yalnız tamamlanmış sınavlar).

### Yapılanlar
- **Domain** (`Sinavlar/`, `Eslestirme/`): `Sinav` aggregate'i sihirbaz taslağının tamamını tutar (dosyalar, optik kayıtları, liste öğrencileri,
  kitapçık anahtarları, eşleştirme kararları, sınav öğrencileri). Tamamlanan adım veriden hesaplanır. Geri dönüp değişiklikte:
  optik değişirse anahtarın "optikten seçilen" satırları ve eşleştirme, liste değişirse eşleştirme, anahtar satırı / kitapçık sayısı değişirse eşleştirme sıfırlanır;
  anahtarın başka bir değişikliği adımı yeniden onaya düşürür ama eşleştirmeyi korur.
  `AnahtarMetni` (`AB[CD]-E`), `CevapAnahtariKurali` (taslak için yapı, İleri için tamamlanma), `Kitapciklar`, `EslestirmeKurali` (tam eşleşme; benzer numara önerisi:
  aynı uzunluk, tek hane farkı, iki yönde tek aday, birden fazla adayda baştaki hane farkı tercih edilir; optikte iki kez geçen numara otomatik eşleşmez),
  `ListeBirlestirme` (iki şube), `SinavTuruKodlari`, `PuanYuvarlama`, `AdSoyadKurali.UyumluMu` (eşleşmede "adlar farklı" ipucu; ASCII ve kesilme hoşgörülü).
  `DosyaMesaji` Domain'e taşındı. Optik parser okunamayan satırın numarasını/adını da döner (`HataliOptikSatiri`).
- **Application**: `SinavServisi`, `SinavDosyaServisi`, `CevapAnahtariServisi`, `EslestirmeServisi`, `SistemAyarlari` (optik format + sınav türü kodları;
  başlangıçta varsayılanla yazılır, yüklemede kullanılan format sınava snapshot olarak kaydedilir). `IDersSinavSorgusu` artık format/durum/adım döner.
- **Infrastructure**: tablolar `sinavlar`, `sinav_dosyalari`, `sinav_dosya_icerikleri` (ham dosya, ayrı tablo), `sinav_optik_kayitlari`, `sinav_liste_ogrencileri`,
  `sinav_cevap_anahtarlari` (sorular jsonb), `sinav_ogrencileri`, `sistem_ayarlari`; migration `SinavTaslagi`.
- **API** (`/api/dersler/{dersId}/sinavlar`, yetki `DersErisimHandler`): `POST` (taslak aç), `GET/DELETE {tur}`;
  `{tur}/dosyalar` (+ `optik`, `sinif-listesi`, `sinif-listesi/{sira}`, `sifirla`); `{tur}/optik-satirlari`; `{tur}/cevap-anahtari` (GET, PUT taslak, `tamamla`, `sifirla`);
  `{tur}/eslestirme` (+ `eslestir`, `coz`, `goz-ardi`, `kitapcik`, `sifirla`, `tamamla`). Dosya sınırı 5 MB.
- **Frontend**: `components/ui/Stepper`, `OnayModali`; `features/sinav-sihirbazi` (sihirbaz sayfası, adım adreste `?adim=`, Sınavı Sil);
  `features/coktan-secmeli` (3 adım). Ders kartı taslağı, tamamlanan adımı, "Kaldığınız Yerden Devam Edin" ve menüde Sınavı Düzenle / Sınavı Sil gösterir.
- **Örnek veri**: `optik-hatali-satir.txt` (bir öğrencinin satırı kesik) eklendi.
- **Ad soyad önerisi** (2. tur, kullanıcı isteği): numarası boş ya da tutmayan optik kayıtlarına `AdSoyadKurali.GucluBenzerMi` ile öneri (Türkçe harf/büyük-küçük harf duyarsız; aynı ad, kesilmiş ad ya da 8+ karakterde tek harf farkı; iki yönde tek aday). Öneri panelinde nedeni rozetle gösterilir. Örnek veride numarası boş iki kayıt artık doğru öğrenciye önerilir.
- **Testler**: birim 249 → 367, entegrasyon 21 → 29 (örnek veriyle uçtan uca 3 adım, hatalı satır, sınav türü uyarısı, dosya sınırları, yetki, silme),
  Vitest 13 → 33. Arayüz Playwright ile ayrı `sds_e2e` veritabanında uçtan uca denendi (masaüstü + mobil; sonra silindi).

### Bilinen eksikler / notlar
- 4. ve 5. adımlar yok: 3. adım kaydedilince sihirbaz orada kalır, ders kartı "3/5 adım" der. Sınav "Tamamlandı" durumuna henüz geçemez (Aşama 6).
- ~~3. adım her yeniden tamamlanışta sınav öğrencilerini baştan oluşturur.~~ Aşama 5'te çözüldü: not düzenleme verileri öğrenci numarasına bağlı, korunur.
- Tamamlanmış sınavda sihirbaz adımları kilitli (düzenleme akışı Aşama 5/6'da).
- Açık uçlu sınav taslağı açılamaz (Aşama 7).
- "Seçili Kayıtları Eşleştir" her seferinde bir optik + bir liste kaydı eşleştirir; toplu işlem öneriler ve göz ardı için var.
- Aynı taslağı iki eğitmen aynı anda düzenlerse son yazan kazanır.
- Ham dosyalar veritabanında saklanıyor, indirme ucu yok.
- Optik form ayarlarının yönetim sayfası Aşama 10'da (ayar şimdilik varsayılan değerle veritabanında).

### Sonraki adım
Aşama 5 – Puanlama + Not düzenleme (ham puan `PuanYuvarlama` ile, ek not kalemleri, elle düzeltme, özet istatistik, Excel'e aktar).

---

## Aşama 5 – Puanlama + Not düzenleme (`asama-5-puanlama-not-duzenleme`)

✅ Tamamlandı: PR #6 ile 2026-10-24'te main'e merge edildi (`65fde7e`), CI yeşil. Kullanıcı elle denedi ve kararları onayladı.

### Kararlar (kullanıcıyla netleşti, GEREKSINIMLER §7.4'e işlendi)
- Sınava girmeyen öğrencinin kalem değerleri ve elle düzeltmeleri saklanır ama uygulanmaz; öğrenci "Girmedi" (−1) kalır, istatistiğe katılmaz.
- Ek puan −Maks ile +Maks arasında (negatif = ceza); sonuç her zaman [0, Maks] aralığına kırpılır. Ağırlıklı not 0–100.
- Standart sapma örneklemdir (n−1, Excel STDSAPMA / STDEV.S).
- Yuvarlama: ham puan tam sayıya yuvarlanır; düzeltilmiş puan bu yuvarlanmış ham puandan hesaplanır ve en sonda bir kez daha yuvarlanır.
- Ağırlıklar toplamı %100 olursa kaydetmeden önce "Sınav puanı nota hiç katılmayacak, emin misiniz?" sorulur.
- Excel'den yüklemede hoca hedef kalemi seçer (mevcut ya da yeni).
- **Aşama 4'teki sorun**: kalemler, değerler ve elle düzeltmeler sınav öğrencisine değil **öğrenci numarasına** bağlı. 1–3. adımlarda ne değişirse değişsin
  (eşleştirme geri alma/sıfırlama, liste/optik yeniden yükleme, anahtar sıfırlama) silinmez; 3. adım yeniden kaydedilince aynı numaraya yeniden uygulanır, yalnızca 4. adımın onayı düşer.

### Yapılanlar
- **Domain** (`Puanlama/`): `PuanlamaKurali.HamPuan` (kitapçık anahtarı, çoklu doğru), `DuzeltilmisPuanKurali` (ağırlıklı → ek puan → kırp → yuvarla),
  `EkNotKurali` (ad, ağırlık, değer aralıkları, ağırlık toplamı), `OzetIstatistik` (toplam/giren, ortalama, medyan, örneklem std. sapma, en yüksek/düşük).
  `Sinav.NotDuzenleme.cs` (partial): `EkNotKalemi` + `OgrenciEkNot` (numaraya bağlı değer, kim/ne zaman), `ElleDuzeltme` (ham ya da düzeltilmiş puan; geçmiş kaydı:
  eski/yeni/hesaplanan, açıklama, kim/ne zaman; son kayıt geçerli, boş yeni puan = kaldırıldı), `NotTablosu()`, `NotIstatistigi()`, `TablodaOlmayanNumaralar()`,
  4. adımın Sıfırla/İleri'si. Ham puan 3. adım kaydedilirken hesaplanır; eşleştirmeyi etkilemeyen anahtar düzeltmesinde yeniden hesaplanır ve elle düzeltilen öğrenci
  "hesaplanan puan değişti" diye işaretlenir. `TamamlananAdim` artık 0–4.
- **Infrastructure**: tablolar `sinav_ek_not_kalemleri`, `sinav_ek_not_degerleri` (anahtar kalem + öğrenci no), `sinav_elle_duzeltmeler`; `sinavlar.NotDuzenlemeOnaylandi`;
  migration `NotDuzenleme`. `IRaporOlusturucu<T>` (Application/Raporlama) ve ilk iki uygulaması: `NotTablosuRaporu` (her kalem ayrı sütun, elle düzeltme açıklaması,
  girmeyen "-", altta özet) ve `EkNotSablonu` (OGRENCINO / ADSOYAD / SINAVNOTU, öğrencilerle dolu).
- **API** (`/api/dersler/{dersId}/sinavlar/{tur}/not-duzenleme`, yetki `DersErisimHandler`): `GET`; `kalemler` (POST), `kalemler/{id}` (PUT, DELETE),
  `kalemler/{id}/degerler` (PUT; tek ya da toplu, boş = sil); `excel-yukle` (multipart: dosya + `kalemId` ya da `yeniKalemAdi/Turu/Agirligi`, gerekirse `degerSutunu`);
  `elle-duzeltme` (POST), `gecmis/{ogrenciNo}`; `sifirla`, `tamamla`; `excel`, `sablon` (dosya).
- **Frontend** (`features/not-duzenleme`): ortak `NotDuzenlemeTablosu` (sıralama, arama, seçim, kalem başına sütun, hücrede düzenleme, "elle" rozeti, ⚠ değişti işareti),
  `KalemModali` (%100 uyarısı, silme onayı), `ExcelYuklemeModali` (hedef kalem, örnek tablo + kurallar, sütun seçimi, sonuç raporu), `TopluDegerModali`,
  `ElleDuzeltmeModali` (ham/düzeltilmiş, kaldır, açıklama, geçmiş), özet kartları, Excel'e Aktar, Şablon İndir. 3. adım kaydedilince 4. adıma geçilir;
  1. adımdaki "Sonraki adımlar etkilenecek" penceresi not düzenleme verilerinin korunacağını söyler. Sihirbaz sayfası ayrı parça (lazy route); ana paket 471 → 431 kB.
- **Testler**: birim 367 → 420 (puanlama, düzeltilmiş puan, istatistik ve ClosedXML formül motoruyla STDEV karşılaştırması, 4. adım ve verilerin korunması: 6 senaryo),
  entegrasyon 29 → 36 (örnek veriyle tüm öğrencilerin ham puanı bağımsız hesapla, Proje %30 Excel'den + Sunum ek puanı + elle düzeltme, eşleştirme geri alınıp
  liste yeniden yüklenip kaydedilince her şeyin aynı kalması, Excel çıktısı ve şablon, hatalı/eşleşmeyen satırlar, yetki), Vitest 33 → 45.
  Arayüz Playwright ile ayrı `sds_e2e` veritabanında uçtan uca denendi (masaüstü + mobil; sonra silindi).

### 2. tur (kullanıcı isteği): "Girmedi" görünen öğrenciye elle puan
- Optik kağıdı okunamadı / kayboldu durumu: "Girmedi" öğrenciye **açıklamayla** elle ham ya da düzeltilmiş puan girilebilir; öğrenci girmiş sayılır
  (`NotSatiri.Girdi` / `ElleGirdi`), kalemleri uygulanır, istatistiğe katılır, geçmişe yazılır. `ElleDuzeltme.GirmeyeneGirildi` (migration `GirmeyeneElleGirilenPuan`)
  girmişken yapılan düzeltmeyi bundan ayırır: o tür düzeltme, öğrenci sonradan girmedi olursa uygulanmaz (önceki karar korunur).
- Arayüz: girmeyen satırda **Puan Gir** düğmesi, zorunlu açıklama, "Elle girildi" rozeti; Excel çıktısında "Girdi (elle)".
- **Sonraki aşamalara not**: sınava girip girmediği için `SinavOgrencisi.Durum` değil not tablosunun `Girdi`si kullanılmalı (analiz, dönem değerlendirmesi, raporlar).
  Elle girdi sayılan öğrencinin optik cevabı yoktur; soru bazlı analize katılmaz.
- Testler: birim 420 → 426, entegrasyon 36 → 37.

### Bilinen eksikler / notlar
- **Harf Notu sütunu yok**: harf şeması henüz yok (Aşama 8/10). Şema gelince düzeltilmiş puana uygulanıp tabloya ve Excel'e eklenecek.
- 5. adım (öğrenme çıktıları) yok; "Notları Kaydet" sonrası sınav hâlâ taslak, "Tamamlandı"ya Aşama 6'da geçecek. Tamamlanmış sınavı düzenleme akışı da Aşama 6'da.
- Kalem değerlerinin yalnızca son hali (kim, ne zaman) saklanır; değer değişikliklerinin geçmişi tutulmaz (elle puan düzeltmelerinin tam geçmişi tutulur).
- Excel yüklemesinde önizleme yok: geçerli satırlar doğrudan yazılır, sonuç raporlanır (geri almak için kalem silinir ya da düzeltilmiş dosya yeniden yüklenir).
- Listeden çıkan öğrencinin saklı değerleri için "temizle" düğmesi yok (yalnızca uyarı gösterilir).
- Kalemlerin sütun sırası değiştirilemez (eklenme sırası).
- Maks. puan sonradan düşürülürse daha önce girilmiş ek puanlar yeni aralığın dışında kalabilir (sonuç yine [0, Maks]'a kırpılır).
- Not tablosu Excel'i sade bir tablo; resmi TF-BM-SBA-01 formu Aşama 9'da.
- Aynı sınavı iki eğitmen aynı anda düzenlerse son yazan kazanır.

### Sonraki adım
Aşama 6 – Öğrenme çıktıları + kitapçık soru eşleştirme ve Sınav Analiz Raporu (GEREKSINIMLER 7.5, 7.6, 9.1).

---

## Aşama 6 – Öğrenme çıktıları + analiz raporu (`asama-6-ogrenme-ciktilari-analiz`)

✅ Tamamlandı: PR #7 ile 2026-10-24'te main'e merge edildi (`da9ced2`), CI yeşil. Kullanıcı elle denedi, kararları ve varsayımları onayladı.
2. turda (kullanıcı isteği) mevcut çıktı önerisi kaldırıldı; yapay zeka gelince eklenecek (aşağıda).

### Kararlar (kullanıcıyla netleşti, GEREKSINIMLER §7.5, §7.6, §9.1'e işlendi)
- Tamamlanmış sınav salt okunur açılır; "Düzenlemeye Aç" verileriyle taslağa döndürür, analiz yeniden tamamlanana kadar kapanır.
- **Çıktı kimliği metinden bağımsız ve kalıcı** (ders kodu düzeyinde katalog `ogrenme_ciktilari`); her sınav metnin o anki halini snapshot olarak yazar.
  Getir / kopyala aynı kimliği kullanır, yeni çıktı yeni kimlik alır (otomatik birleştirme yok).
- Mevcut çıktı önerisi (aynı/benzer metin yazınca) kaldırıldı; yapay zeka servisi gelince eklenecek (2. tur, kullanıcı isteği).
- p(s) öğrencinin kendi kitapçığından; eşlenen sorularda puan farkı uyarıdır, engel değil.
- Optik cevabı olmayan (elle puan girilen) öğrenci kartlara/başarı oranına/dağılıma katılır, soru-şık-çıktı analizine katılmaz.
- Şık dağılımında kitapçık süzgeci. "Excel İndir" şimdilik sade analiz Excel'i; resmi form Aşama 9.

### Yapılanlar
- **Domain** (`OgrenmeCiktilari/`): `CiktiBasariKurali` (öğrenci başarısı Σa/Σp×100, sınıf ortalaması, eşiğe ulaşan oranı; soru yoksa boş),
  `KitapcikEslemeKurali` (permütasyon denetimi, cevapları A numarasına çevirme, puan farkları), `SinavAnalizKurali` (başarı oranı, %10'luk dağılım,
  soru doğru oranı + kitapçık bazında şık dağılımı), `AnalizKurallari` (geçme 60, çıktı %50), `OgrenmeCiktisi` (katalog) + `CiktiMetni`
  (temizleme, karşılaştırma anahtarı), `SinavCiktisi` (snapshot metin + A numaralı sorular), `KitapcikSoruEslemesi`.
  `Sinav.OgrenmeCiktilari.cs`: eşleme kaydet/sıfırla, çıktıları kaydet, uyarılar, `Tamamla` (eşik snapshot'ı, `TamamlananAdim` 5), `DuzenlemeyeAc`, `Analiz`.
  Anahtarın soru/kitapçık sayısı değişince 5. adım verileri temizlenir. `TurkceMetin.YonelmeEki` ("ÖÇ2'ye").
- **Application**: `OgrenmeCiktisiServisi` (katalog kimliği ders kodunu denetler, metin düzeltmesi katalogda kimliği koruyarak güncellenir),
  `IOgrenmeCiktisiKaynagi` (+ `SistemOgrenmeCiktisiKaynagi`: aynı ders kodunun sınavlarında kullanılan çıktılar, kullanım etiketleriyle),
  `IOgrenmeCiktisiDeposu` (kopya kaynakları), `SinavAnalizServisi`, `SistemAyarlari.AnalizKurallariAsync`.
- **Infrastructure**: tablolar `ogrenme_ciktilari`, `sinav_ciktilari`, `sinav_kitapcik_eslemeleri`; `sinavlar.AnalizKurallari`, `TamamlanmaTarihi`;
  migration `OgrenmeCiktilari`. `SinavAnalizRaporu` (Özet / Sorular / Öğrenme Çıktıları, formülsüz).
- **API**: `{tur}/ogrenme-ciktilari` (GET, PUT, `tamamla`, `kopya-kaynaklari`), `{tur}/kitapcik-eslemesi` (PUT, `sifirla`), `{tur}/duzenlemeye-ac`,
  `{tur}/analiz` (+ `excel`), `/api/dersler/{dersId}/ogrenme-ciktilari` (Getir). Hepsi `DersErisimHandler` ile.
- **Frontend**: `features/ogrenme-ciktilari` (ortak `OgrenmeCiktilariAdimi`, `CiktiMatrisi`: sabit başlık/sütun, sürükleyerek aralık, klavye, satırı temizle,
  tüm sorular, sütun uyarısı, satır sonu soru·puan; Getir ve Kopyala pencereleri; listede aynı metin engeli; taslak kaydet), `coktan-secmeli/KitapcikEslestirmePaneli`
  (seçilen numara tekrar seçilemez, toplu giriş, puan uyarıları), `features/analiz` (ayrı parça: kartlar, genel bilgiler, puan dağılımı (Recharts),
  çıktı başarısı, soru halkaları, şık dağılımı, öğrenci incelemesi, yazdırma CSS'i, Excel İndir). Sihirbaz 5 adım; tamamlanmış sınavda adımlar
  `fieldset disabled` ile salt okunur. Ders kartında Analiz menüsü ve "Analizi Gör".
- **Testler**: birim 426 → 471 (elle hesaplanmış örnek: 3 öğrenci, 5 soru, 2 çıktı, A/B; 5. adım yaşam döngüsü; kurallar), entegrasyon 37 → 43
  (örnek veriyle bağımsız hesap, **finalde metin düzeltilse de vize ve final aynı çıktı**, başka ders kodunun çıktısı reddedilir, kilit/düzenlemeye açma,
  Excel, yetki), Vitest 45 → 60. Arayüz Playwright ile ayrı `sds_e2e` veritabanında uçtan uca denendi (masaüstü + mobil; sonra silindi).

### Bilinen eksikler / notlar
- Resmi TF-BM-SBA-01 Excel'i (zorluk derecesi, İOK kağıt) Aşama 9'da; analiz Excel'i şimdilik sade.
- Yapay Zeka Yorumu kartı yok (Aşama 11).
- Açık uçlu sınavın 5. adımı ve analizi Aşama 7'de (`OgrenmeCiktilariAdimi` ve `CiktiBasariKurali` hazır, kısmi puanı destekliyor).
- Dönem düzeyinde çıktı birleştirmesi (kimliğe göre, sınav ağırlıklı) Aşama 8'de.
- Analiz eşikleri (`AnalizKurallari`) ayrı bir ayar; Aşama 10'da notlandırma yönetmeliğindeki geçme eşiğiyle birleştirilmeli.
- Matriste sürükleme fareyle; dokunmatik ekranda hücreler tek tek işaretlenir.
- Kullanılmayan katalog çıktıları (eklenip kaydedilmeden önce silinen değil, kaydedilip sonra sınavdan çıkarılan) veritabanında kalır, "Getir"de görünmez.
- Analiz sayfası parçası Recharts nedeniyle 400 kB (gzip 113 kB); yalnız analiz açılınca yüklenir.

- `ozet.md`'deki 4 varsayım kullanıcı tarafından onaylandı (sorusuz çıktı tamamlamayı engellemez, `AnalizKurallari` ayrı ayar, kullanılmayan katalog çıktısı "Getir"de görünmez, Kopyala katalogdaki son metni kullanır).

### Sonraki aşamalara devreden işler
- [x] **Aşama 10:** (✅ migration gerekmedi: geçme eşiği artık yalnız yönetmelikten okunuyor, `AnalizKurallari` ayarında yalnız çıktı eşiği anlam taşıyor) `AnalizKurallari` (`GecmeEsigi` 60, `CiktiEsigi` %50) ayrı `SistemAyari` olmaktan çıkarılıp notlandırma yönetmeliği şemasıyla birleştirilecek; geçme eşiği yönetmelikten okunacak, sınava snapshot yine `Tamamla` anında yazılacak. Mevcut sınavlardaki snapshot'lar değişmeyecek; ayarın taşınması için migration gerekir.
- [ ] **Yapay zeka gelince eklenecek:** öğrenme çıktısı eklerken dersin mevcut çıktılarından aynı/benzer olanı önerme. Sunucuda yer hazır: `Sds.Application/YapayZeka/IYapayZekaServisi.BenzerCiktilariOnerAsync` (şimdilik `BosYapayZekaServisi` boş liste döner, DI'da kayıtlı). Yapılacak: gerçek servis + `ogrenme-ciktilari/oneri` ucu; arayüzde `OgrenmeCiktilariAdimi` › `yeniEkle` içindeki işaretli yerde öneri kutusu ("Mevcut Çıktıyı Kullan" aynı kimlikle ekler, "Yeni Çıktı Olarak Ekle" yeni kimlik). Kimlik kuralı aynı kalır, otomatik birleştirme yok.

### Sonraki adım
Aşama 7 – Açık uçlu sihirbaz ve açık uçlu analiz.

---

## Ara iş – Gerçek veri uyarlaması (`gercek-veri-uyarlama`)

✅ Tamamlandı: PR #8 ile 2026-12-08'de main'e merge edildi (`1371969`), CI yeşil.
Hocanın verdiği gerçek optik çıktısı ve sınıf listesi `gercek-veri/` altında; klasör `.gitignore`'da, repoya hiçbir gerçek ad/numara girmedi.

### Yapılanlar
- **Optik varsayılan ayarı** gerçek konumlara çekildi: no 0–8, sınav türü 18, kitapçık 20, ad 21–41, cevaplar 42'den satır sonuna (formda 100 soruluk yer;
  42–66 sabitlenmedi). Satır sonu boşlukları kırpılır; soru sayısı önerisi anahtar satırları varsa yalnız onlardan gelir.
  Veritabanında Aşama 2'nin varsayılanı (`OptikFormatAyari.EskiVarsayilan`) duruyorsa API açılışta yenisiyle değiştirir; yönetici değiştirmişse dokunmaz, sınav snapshot'ları değişmez.
- **Anahtar satırları** (`OgrenciNoKurali.AnahtarNumarasiMi`: numaranın tamamı sıfır): hiçbir zaman öğrenci sayılmaz (`Sinav.OgrenciOptikKayitlari`);
  boş ad/tekrar uyarısı verilmez. 2. adımda her kitapçık, kitapçık alanı o harf olan anahtar satırıyla ön seçili gelir (`CevapAnahtariServisi.Baslangic`); hoca değiştirebilir.
  "Optikten seç" listesinde "Cevap anahtarı" etiketi; 1. adım özetinde "N öğrenci + M cevap anahtarı satırı".
- **Okunamayan hane**: öğrenci numarası her zaman 9 hane; numara alanı kırpılmaz, içindeki boşluk/`*`/`-` (baştaki ve sondaki dahil) okunamayan hanedir.
  Satır hatalı sayılmaz, uyarı verilir. Yeni öneri türü `OneriTuru.OkunamayanHane` (`BenzerNumaraKurali.JokerHane`, `EslestirmeKurali.OkunamayanHaneOnerileri`):
  okunan haneleri aynı tek numara, iki yönde de tek olmalı. Sıra: benzer numara → okunamayan hane → ad benzerliği. Arayüzde okunamayan hane `?` ile vurgulu.
  Alan tamamen boşsa yine `BOS-xx`.
- **Sınıf listesi**: gerçek biçim (1. satırda `OGRENCINO`, `ADSOYAD`, `SINAVNOTU` boş; numaralar Genel biçimli sayı hücresi) okuyucuda zaten tanınıyordu; testle bağlandı.
- **Örnek veri üreticisi** gerçek biçimde üretir: `optik.txt` (UTF-8, BOM yok, CRLF, 142 karakter, son satır kırpık, en üstte A/B anahtar satırları, 1 okunamayan haneli numara),
  `sinif-listesi.xlsx` gerçek biçimde; eski düzenler `sinif-listesi-obis.xlsx`, `optik-1254.txt`.
- **Demo betikleri** (`demo-baslat.sh`, `demo-durdur.sh`, `demo-veri-hazirla.sh`, KURULUM §8). `demo-veri-hazirla.sh` örnek veriyi her seferinde yeniden üretir,
  silmeden önce veritabanını repo dışına yedekler (`../sds-yedekler/`, `SDS_YEDEK_KLASORU`).
- **Testler**: birim 471 → 511, entegrasyon 43 → 46. `backend/tests/TestVerisi/`: gerçek biçimde, sahte adlı küçük optik ve sınıf listesi (CI'de uçtan uca test).
  Gerçek dosyalarla uçtan uca test (`GercekBicimTestleri`, `[GercekVeriFact]`) `gercek-veri/` yoksa atlanır; sonuç beklenenle birebir
  (15 öğrenci / 17 liste, 13 otomatik, 2 öneri, 2 girmedi, ortalama 30,13). Vitest 60/60.
- GEREKSINIMLER §7.1/§7.3 güncellendi ("anahtar satırı otomatik tanınmaz" kararının yerine yeni karar).

### Bilinen eksikler / notlar
- Anahtar satırı kuralı ("numara tamamı sıfır") ve 9 haneli numara varsayımı kodda; gerekirse Aşama 10'da optik form ayarlarına taşınabilir.
- Sınav türü kodları hâlâ `[AÇIK]`; gerçek dosyada yalnız `1` (Vize) görüldü.

### Sonraki adım
Aşama 7 – Açık uçlu sihirbaz ve açık uçlu analiz.

---

## Aşama 7 – Açık uçlu sihirbaz ve analiz (`asama-7-acik-uclu`)

✅ PR #9 ile main'e merge edildi (CI yeşil).

### Yapılanlar
- **Domain**:
  - `Puanlama/AcikUcluPuanKurali`: boş/0/girmedi ayrımı, soru toplamı, tam puan ve maksimum denetimi (satır numarasıyla), SINAVNOTU uyuşmazlık uyarısı.
  - `Sinav.AcikUclu`:
    - 2. adım `SoruYapisiniKaydet`: soru tam puanları tek kitapçıklı (A) anahtar yapısında, cevapsız; çıktı matrisi ve puan toplamları ortak kodla çalışır.
    - 3. adım: numaraya bağlı taslak puanlar `SinavPuanKaydi` (`PuanlariYaz`, `NotYuklemeTablosu`, `PuanlariTamamla`). `SinavOgrencisi.SoruPuanlari` eklendi.
    - `AcikUcluAnaliz`: kartlar, puan dağılımı, soru ortalamaları, çıktı başarısı. Soru bazlı puan yoksa çıktı başarısı boş ("hesaplanamadı").
  - Biçim korumaları: optik, cevap anahtarı, eşleştirme ve çoktan seçmeli analiz açık uçluda reddedilir; tersi de.
  - Adım durumları ortak: açık uçluda 1 = liste, 2 = `AnahtarTamam`, 3 = `EslestirmeTamam`.
- **Application/API** (`AcikUcluController`, `api/.../acik-uclu/...`):
  - Uçlar: soru yapısı; puan tablosu; puan dosyası yükleme (sütun seçimi, listede olmayan numaralar raporlanır); elle giriş; tamamla; sıfırla.
  - Şablon (`OGRENCINO, ADSOYAD, S1..Sn, SINAVNOTU`, sınıf listesiyle dolu); açık uçlu analiz ve Excel'i.
  - Açık uçlu sınıf listesindeki puanlar 1. adımda otomatik alınır; boşsa bilgi mesajı verilir.
  - Migration `AcikUcluSinav`.
- **Frontend** (`features/acik-uclu`):
  - Sınıf Listesi, Soru Sayısı ve Not Yükleme adımları. Not Yükleme'de şablon, dosya, tabloda elle (soru bazlı ya da toplam) giriş, satır hata/uyarıları.
  - Not Düzenleme ve Öğrenme Çıktıları ortak bileşen; kitapçık paneli açık uçluda gizli.
  - Analiz sayfası biçime göre açılır (`AcikUcluAnaliz`): kartlar, öğrenci seçimi, puan dağılımı, "Öğrenim Çıktıları ve Soru Eşleşmeleri", soru bazlı başarı, Yazdır, Excel. Şık dağılımı yok.
  - `CiktiBasarilari` iki biçimde ortak.
- **Örnek veri**: `acik-uclu-puanlar.xlsx` (S1..S10 + SINAVNOTU, girmeyenler boş/GR) ve `acik-uclu-yalniz-puan.xlsx` gerçek liste biçiminde. Demo betiği BIL301 Final'i (açık uçlu) de tamamlıyor.
- **Testler**:
  - Birim 511 → 533: elle hesaplanmış örnek (5 soru, 2 çıktı, yalnız toplamlı ve girmeyen öğrenci), boş/0/G/GR/GİRMEDİ/- okuma testleri.
  - Entegrasyon 46 → 51: uçtan uca, puanlı listeden, yalnız toplam, listede olmayan numara/tam puan aşımı/elle düzeltme, gerçek sınıf listesiyle (yoksa atlanır).
  - Vitest 60 → 63.
  - Arayüz headless tarayıcıyla denendi; gerçek liste geçici bir sınavda, sonra silindi.

### Bilinen eksikler / notlar
- **Harf notu (Aşama 8'e devredildi)**: not düzenleme tablosundaki Harf Notu sütunu ile açık uçlu analizdeki öğrenci harf notu ve Harf Notu Dağılımı, notlandırma yönetmeliğinin harf şemasına bağlı. Analizde yer tutucu var.
- Elle girilen ham/düzeltilmiş puan (4. adım) soru puanlarını değiştirmez; çıktı başarısı soru puanlarından hesaplanır (çoktan seçmelideki optik cevaplarla aynı yaklaşım).
- Soru puanı kısmen boşsa boş sorular 0 sayılır; ayrıca uyarı verilmez.

### Sonraki adım
Aşama 8 – Dönem değerlendirme (ağırlıklı ortalama, bütünleme, harf notu, Geçti/Şartlı/Kaldı, GANO).

---

## Aşama 8 – Dönem değerlendirme (`asama-8-donem-degerlendirme`)

✅ PR #10 ile main'e merge edildi (CI yeşil; `asama-7-acik-uclu` üzerinden açılmıştı).

### Kararlar (kullanıcıyla netleşti, GEREKSINIMLER §7.4, §9.2, §9.4, §10'a işlendi)
- Hiçbir sınava girmeyen öğrenci FF / Kaldı ama ayrıca **"Sınavlara girmedi"** (süzülebilir); Giren sayılmaz, başarı oranına ve dağılımlara katılmaz.
- Öğrenci yalnızca bazı ana sınav listelerinde varsa (vize ve final; final yoksa bütünleme) raporda **uyarı**, satırda rozet, "Eksik liste" süzgeci.
- Öğrenci kümesi üç listenin birleşimi. Maks. puanı 100 olmayan sınav 100'e ölçeklenir.
- Analizdeki `AnalizKurallari.GecmeEsigi` Aşama 10'a kadar ayrı ayar kalır. Harf notu dağılımı çoktan seçmeli analize de eklendi.
- Snapshot: sınav tamamlanırken harf şeması sınava; dönem değerlendirmesi ilk açılınca tüm kurallar dönem kaydına. Yeni kural onaylı "Güncel kurallarla yeniden hesapla" ile.

### Yapılanlar
- **Domain** (`Notlandirma/`):
  - `NotlandirmaYonetmeligi` (+ `HarfNotuSemasi`, `HarfAraligi`, doğrulama), `HarfNotuKurali` (100'e ölçekleme, harf, dağılım),
    `DonemNotuKurali` (etkin sınav, ağırlıklı ortalama, durum, özet, dönem çıktı başarısı), `DonemHesabi` (sınavlar + snapshot + GANO → rapor).
  - `DonemDegerlendirmesi` (ders başına tek kayıt: `DonemKurallari` snapshot'ı, GANO'lar) ve `OgrenciGano`.
  - `Sinav.HarfSemasi`: `Tamamla(kurallar, harfSemasi, zaman)` ile yazılır.
- **Application**: `SistemAyarlari.NotlandirmaYonetmeligiAsync` (varsayılan başlangıçta yazılır), `DonemDegerlendirmeServisi` (rapor, yeniden hesapla, GANO tablo/Excel),
  not düzenleme satırında `Harf` ve `HarfSemasi`, iki analizde öğrenci harfi + `HarfDagilimi`.
- **Infrastructure**: tablolar `donem_degerlendirmeleri` (DersId tekil, ders silinince silinir), `ogrenci_ganolari`; `sinavlar.HarfSemasi`.
  Migration `DonemDegerlendirme`: mevcut tamamlanmış sınavlara varsayılan şemayı yazar. Not tablosu ve iki analiz Excel'ine harf sütunu / dağılımı.
- **API** (`/api/dersler/{dersId}/donem-degerlendirme`, `DersErisimHandler`): `GET`, `POST yeniden-hesapla`, `PUT gano`, `POST gano/excel-yukle`.
- **Frontend** (`features/donem`, ayrı parça): kartlar, kural bilgisi ve "yeniden hesapla", uyarılar, Sınav Ortalamaları Karşılaştırması, Dönem Başarı Özeti
  (halka + sınav istatistikleri), Harf Notu Dağılımı (tıklayınca süzer), Ağırlıklı Puan Dağılımı (ortalama aralığı vurgulu), Öğrenme Çıktıları (Dönem),
  Tüm Öğrenci Listesi (harf/durum süzgeçleri, arama, sıralama, hücrede GANO), GANO Yükle penceresi. Ders kartındaki düğme sayfayı açar.
  Not düzenleme tablosuna Harf Notu sütunu; iki analiz sayfasına öğrenci harfi ve Harf Notu Dağılımı kartı.
- **Testler**: birim 533 → 584 (elle hesaplanmış 8 öğrencilik dönem örneği, GANO sınırları, şema/yönetmelik doğrulaması, gerçek `Sinav` nesneleriyle dönem hesabı,
  elle hesaplanmış dönem çıktı örneği, snapshot), entegrasyon 51 → 54 (elle hesaplanmış örnekle uçtan uca + GANO tablo/Excel, kurallar değişince eski rapor
  değişmez / yeniden hesaplayınca yeni kural, taslak sınav uyarısı, yetki), Vitest 63 → 70. Arayüz headless tarayıcıyla denendi (masaüstü + mobil, konsol hatasız).

### Bilinen eksikler / notlar
- Dönem Excel'i (4 sayfa) Aşama 9'da; düğme pasif.
- Notlandırma yönetmeliğini düzenleme sayfası ve birden fazla şema Aşama 10'da (şimdilik tek şema, `SistemAyari` JSON'unda). Aşama 10'da `AnalizKurallari.GecmeEsigi` ile birleştirilecek.
- Taslak sınavın harf sütunu güncel şemayla gösterilir; sınav tamamlanınca şema donar. "Düzenlemeye Aç" + yeniden tamamlamada o anki şema yeniden kopyalanır (analiz eşikleriyle aynı davranış).
- Dönem raporu GET'i kayıt yoksa oluşturur (snapshot ilk açılışta alınır).
- GANO değişiklik geçmişi tutulmaz (son değer, kim, ne zaman).

### Sonraki adım
Aşama 9 – Excel raporları: TF-BM-SBA-01 (Analiz / Liste / İOK Kağıt) ve dönem Excel'i (4 sayfa).

---

## Aşama 9 – Excel raporları (`asama-9-excel-raporlari`)

✅ PR #11 ile main'e merge edildi (CI yeşil).

### Kararlar (GEREKSINIMLER §9.1, §9.3, §9.4'e işlendi)
- `gercek-veri/` altında TF-BM-SBA-01 şablonu yok; form §9.3'teki tarife göre üretildi (şablon gelince yalnız `SinavFormuRaporu` değişir).
- Form iki formatta da; sade analiz Excel'i korunur, analiz sayfasında ayrı "Resmi Form (TF-BM-SBA-01)" düğmesi.
- Sınav tarihi sistemde yok → boş hücre. Grup sayısı = kitapçık sayısı. Aralıklar 100 üzerinden; ortalama/std sınavın kendi ölçeğinde.
- Soru ortalaması, zorluk ve İOK yalnız soru bazlı verisi olanlardan; Orta = sınıf ortalamasına en yakın, eşitlikte küçük numara.
- Hiçbir hücrede formül yok (İOK başlıklarında `#DEĞER!` oluşmaz); grafikler yerel Excel grafiği.

### Yapılanlar
- **Domain** `Raporlama/SinavFormuKurali`: puan aralığı tablosu (88–100 … 0–15, sayı ve yüzde), 0–15 dahil/hariç ortalama, std. sapma,
  soru sınıf ortalaması, zorluk derecesi (`ZorlukEsikleri`: ≥80 → 1 … <20 → 5), İyi/Orta/Kötü kağıt seçimi.
- **Application**: `SinavFormuServisi` (analiz verisinden form verisi, eğitmen adları, tüm liste), `DonemDegerlendirmeServisi.ExcelAsync` (sınav harfleri dönem snapshot şemasıyla).
- **Infrastructure**: `SinavFormuRaporu` (Analiz / Liste / İOK Kağıt; başlık bloğu, ders ve sınav bilgileri, aralık tablosu, çıktılar + başarıları,
  değerlendirme kutusu, 20 soruluk bloklarla matris + puan + sınıf ortalaması + zorluk, A4 sayfa ayarı), `ExcelGrafikleri` (OpenXML ile yerel sütun grafiği:
  "Sorulara Göre Ortalama Puanlar", "Tüm Notlar için Histogram"), `DonemExcelRaporu` (4 sayfa).
- **API**: `GET .../sinavlar/{tur}/analiz/resmi-form`, `GET .../donem-degerlendirme/excel` (ikisi de `DersErisimHandler`).
- **Frontend**: ortak `IndirDugmesi`; iki analiz sayfasında "Resmi Form (TF-BM-SBA-01)", dönem sayfasında "Excel İndir" etkin.
- **Testler**: birim 584 → 613 (elle hesaplanmış 7 öğrencilik form örneği, zorluk sınırları, eşitlik, ölçekleme; Excel hücreleri, formül/hata yok,
  OpenXML şema doğrulaması, 45 soruda bloklar), entegrasyon 54 → 56 (çoktan seçmeli ve açık uçlu resmi form analizle tutarlı, dönem Excel'i elle hesaplanmış örnekle, yetki).
  Arayüz headless tarayıcıyla: üç indirme düğmesi doğru dosya adıyla iniyor, konsol hatasız.

### Bilinen eksikler / notlar
- Grafikler ve sayfa yerleşimi Excel'de gözle kontrol edilmeli (bu ortamda Excel/LibreOffice yok; dosyalar OpenXML doğrulayıcısından geçiyor).
- Sınav tarihi alanı yok; gerekirse sınava "tarih" alanı eklenip forma yazılabilir.
- Gerçek şablon gelince hücre yerleşimi ona uydurulacak.

### Sonraki adım
Aşama 10 – Yönetim paneli (kullanıcı işlemleri, notlandırma yönetmeliği + `AnalizKurallari` birleştirmesi, optik form ayarları + canlı önizleme).

## Aşama 10 – Yönetim paneli (`asama-10-yonetim-paneli`)

✅ PR #12 ile main'e merge edildi (CI yeşil).

### Kararlar (GEREKSINIMLER §11'e işlendi)
- **Geçme eşiğinin tek kaynağı notlandırma yönetmeliği.** `SistemAyarlari.AnalizKurallariAsync` geçme eşiğini yönetmelikten, çıktı eşiğini
  `AnalizKurallari` ayarından okur; yönetmelik kaydedilirken `AnalizKurallari` da aynı eşikle yazılır. Veri taşıma/migration gerekmedi;
  tamamlanmış sınavlardaki snapshot'lar değişmez.
- **Birden çok harf şeması** `HarfNotuSemalari` ayarında (ad + sürüm + aralıklar); etkin şema yönetmeliğin içinde kalır (snapshot biçimi değişmedi).
  Alt sınırları değişen şema kaydedilince sürümü 1 artar; ad büyük/küçük harf duyarsız; kullanılan şema silinemez.
- **Yeni kullanıcı** yalnız öğretim üyesi olarak eklenir (istenirse + yönetici); ilk şifre şifre sıfırlamadaki kuralla aynı (`eposta@öncesi + personelNo + *`),
  ilk girişte değiştirilmesi zorunlu, yanıtta bir kez gösterilir. Kullanıcı silinmez, **pasifleştirilir** (dersleri/kayıtları korunur).
- Yönetici kendi yönetici yetkisini alamaz ve kendini pasifleştiremez. Dersi olan kullanıcının öğretim üyesi rolü alınamaz.
  Rol değişikliği güvenlik damgasını yeniler (açık oturum kapanır). Dersin son eğitmeni çıkarılamaz; yalnız aktif öğretim üyeleri atanabilir.
- **Optik canlı önizleme** istemci tarafında: sunucu gerçek düzende 4 sahte satır verir (anahtar, iki öğrenci – biri okunamayan haneli –, numarası boş satır);
  yönetici kendi .txt'sini de seçebilir, dosya sunucuya gönderilmez (UTF-8 değilse Windows-1254). Sınav türü kodları da bu sayfada.

### Yapılanlar
- **Domain**: `Kullanici.RolleriDegistir`, `Ders.EgitmenCikar`, `HarfSemasiKatalogu` (kaydet/sürüm/sil), `OptikOrnekSatirlari`,
  `SinavTuruKodlari.Dogrula/Olustur`, `TurkceMetin.BuyukHarf`.
- **Application**: `KullaniciYonetimServisi` (liste, ekle, rol, aktif/pasif, yılın dersleri, eğitmen ata/çıkar), `AyarYonetimServisi`
  (notlandırma get/put, şema sil, optik form get/put), `SistemAyarlari` (harf şemaları, genel `YazAsync`, güncelleme tarihi).
- **API** (`[Authorize(Policy = Yonetici)]`): `api/yonetim/kullanicilar…`, `api/yonetim/dersler…`, `api/yonetim/notlandirma…`, `api/yonetim/optik-form`.
- **Frontend**: Kullanıcı İşlemleri (tablo, ekleme modalı + ilk şifre, yetki/pasifleştirme onayı, yıla göre ders eğitmenleri), Notlandırma Yönetmeliği
  (şema seçimi/yeni şema, harf alt sınırları + aralıklar, not ölçeği çubuğu, Vize/Final/Bütünleme, geçme/GANO/çıktı eşiği, şartlı harfler, istemci doğrulaması),
  Optik Form Ayarları (başlangıç/bitiş, sınav türü kodları, renkli canlı önizleme + okunan değerler tablosu, kendi .txt ile deneme).
- **Testler**: birim 613 → 630, entegrasyon 56 → 63 (kullanıcı ekleme + ilk giriş, yetki ve oturum, pasifleştirme, eğitmen ata/çıkar, yönetmelik ve optik doğrulamaları,
  geçme eşiğinin analize akışı, kurallar değişince eski dönem kaydının değişmemesi – artık yönetim API'si üzerinden), Vitest 70 → 79 (önizleme bölme/okuma, doğrulama, kodlama).
  Arayüz headless tarayıcıyla: üç sayfa açılıyor, kullanıcı ekleniyor, Vize değişince Final/Bütünleme güncelleniyor, çakışan alan kaydı engelliyor, konsol hatasız.

### Bilinen eksikler / notlar
- Kullanıcı bilgisi (ad, e-posta) düzenleme yok; gerekirse sonradan eklenebilir.
- Yönetici tarafından ders oluşturma yok (dersi eğitmen oluşturur, yönetici eğitmen atar).

### Sonraki adım
Aşama 11 – Yapay zeka yer tutucusu, Docker ile tam paketleme, README, demo.

## Aşama 11 – Yapay zeka yer tutucusu, Docker paketleme, README (`asama-11-paketleme`)

✅ PR #13 ile main'e merge edildi (CI yeşil, Docker duman testi dahil).

### Kararlar
- `docker compose up --build` tek komutla db + api + web açar; web (nginx) 80'de, `/api`'yi içerideki api:8080'e aktarır. API dışarı açılmaz
  (yerel `dotnet run` 5080'i ile çakışmaz). Değerler `.env`'den; `POSTGRES_PASSWORD` ve `Jwt__Anahtar` yoksa compose açık bir hatayla durur.
- API açılışta migration + varsayılan ayarlar + (boş veritabanında, `Tohumlama__DemoHesaplar` kapalı değilse) demo hesapları. Ayrı bir migration konteyneri yok.
- API sağlık kontrolü port açıklığıyla (aspnet imajında curl yok; Program.cs migration'ı dinlemeye başlamadan önce yapar).
- `demo-veri-hazirla.sh --docker`: aynı demo verisini Docker'daki sisteme kurar (silmeden önce yedek alır).
- CI'a "Docker (imajlar + duman testi)" işi eklendi: imajları derler, sistemi açar, sağlık/SPA/giriş denetler.
- Yapay zeka: durum ucu + "Yapay Zeka Yorumu" kartı ("Yakında"), `SinavYorumuUretAsync` arayüzü (GEREKSINIMLER §12).

### Yapılanlar
- `backend/Dockerfile` (sdk → aspnet, restore katmanı önbellekli, `USER app`, TZ İstanbul), `frontend/Dockerfile` (node 22 → nginx 1.27), `frontend/nginx.conf`
  (SPA yönlendirmesi, `/assets` uzun önbellek, 8 MB yükleme), tam `docker-compose.yml`, `.dockerignore`'lar, `.env.example` (WEB_PORT, Tohumlama).
- `README.md`: Docker ile hızlı başlangıç, demo hesapları, demo verisi, 10 dakikalık demo senaryosu, yerel geliştirme, testler, yapılandırma.
- Testler: birim 630 → 632 (boş yapay zeka servisi: durum, yorum, öneri), entegrasyon 63 → 64 (durum ucu + giriş zorunluluğu). Docker'da elle: giriş, optik yükleme (nginx üzerinden),
  üç Excel indirmesi, yapay zeka kartı, sayfa yenileme (SPA) headless tarayıcıyla, konsol hatasız; `demo-veri-hazirla.sh --docker` uçtan uca.

### Bilinen eksikler / notlar
- HTTPS yok (yerel demo). Gerçek sunucuda nginx'e sertifika ya da önüne bir ters vekil eklenmeli.
- Yapay zeka servisi okul API'si gelince `IYapayZekaServisi`'nin gerçek uygulaması yazılıp DI kaydı değiştirilecek.

### Sonraki adım
Planlanan 12 aşamanın tamamı bitti. Kalanlar `docs/ozet.md` › Bilinen eksikler'de: gerçek TF-BM-SBA-01 şablonu, yapay zeka servisi, HTTPS, elle test listesindeki gözle kontroller.

## Son düzenlemeler (`son-duzenlemeler`, PR #14, v1.0)

Branch push edildi, merge edilmedi (kullanıcı baştan elle test edecek). Özet ve tüm bilgi metinleri: `docs/ozet.md`.

### Kararlar
- **Bilgi kutusu**: başlığın yanında "Bilgi" düğmesi, kutu başlığın hemen altında. Durum `localStorage`'da sayfa bazında (`sds.bilgi.<anahtar>`),
  ilk açılışta açık. Sihirbazın her adımının ve iki sınav türünün ayrı metni/durumu var (21 anahtar). Yazdırmada gizli.
  Metinler `frontend/src/lib/bilgiMetinleri.ts`'de; yazım kuralları testle denetlenir.
- **Derse özgü örnekler**: yalnız öğrenme çıktısı placeholder'ı derse özgüydü, genel ifadeyle değişti. Elle düzeltmedeki "itiraz: 7. sorunun cevabı düzeltildi"
  kullanıcının kararıyla kaldı.
- **Sınav tarihi**: `Sinav.SinavTarihi` (`DateOnly?`, `date`). Hesaplara girmediği için tamamlanmış sınavda da değiştirilebilir; durum ve adımlar etkilenmez.
  Arayüzde alan salt okunur `fieldset`'in dışında. 2000–2099 dışı yazım hatası sayılır. Raporlarda `dd.MM.yyyy` metni.
  Dönem Excel'inde Sınav İstatistikleri'ne sütun **sona** eklendi (mevcut sütunlar kaymasın diye).

### Yapılanlar
- Frontend: `components/bilgi/` (BilgiDugmesi, BilgiKutusu, BilgiliBaslik, useBilgiKutusu), `lib/bilgiDurumu.ts`, `lib/bilgiMetinleri.ts`;
  giriş, şifre değiştirme, pano, ders, sihirbaz (10 adım), iki analiz, dönem, dört yönetim sayfasına eklendi.
  `SinavTarihiAlani` (1. adım), `useSinavTarihiKaydet`, analiz ekranında tarih (başlık + Genel Bilgiler).
- Backend: `SinavTarihiBelirle`, `SinavTarihiIstegi`, `PUT …/sinavlar/{tur}/tarih`, `SinavDto`/`GenelBilgiDto`/`DonemSinavOzetiDto`'ya tarih,
  migration `SinavTarihi`; TF-BM-SBA-01, iki analiz Excel'i, dönem Excel'i.
- `demo-veri-hazirla.sh`: Vize 16.11.2026, Final 11.01.2027.
- Testler: birim 632 → 643 (sınav tarihi domain + formda tarih hücresi), entegrasyon 64 → 66 (tamamlanmış sınavda tarih + üç rapor + doğrulama, yetki;
  dönem Excel'inde tarih), Vitest 79 → 148 (bilgi metni kuralları, kutu durumu, adım anahtarları, tarih biçimi).
  Headless tarayıcı: 21 sayfa, durum kalıcılığı, tamamlanmış sınavda tarih kaydı, mobil, konsol hatasız.

### İkinci tur (kullanıcı düzeltmeleri)
- 11 bilgi metni kullanıcının verdiği metinlerle aynen değişti; kalan metinlerde noktalı virgül yok (test de denetliyor).
- Dönem Değerlendirme ekranında sınav istatistiklerinde sınav tarihi ("Vize · 16.11.2026").
- Testler değişmedi (birim 643, entegrasyon 66, Vitest 148); Docker yeniden derlendi, demo verisi yeniden kurulmadı.

### Üçüncü tur (son işler)
- TF-BM-SBA-01 Liste sayfası: "Ham Puan" ve "Düzeltilmiş Puan" ayrı sütun; ek not kalemi ya da elle düzeltme varsa başlığın altında kısa not;
  Analiz sayfasında ortalama ve std sapma etiketleri "düz. puan" diyor. Testleri yazıldı.
- Temizlik (davranış değişmedi, ayrı commit'ler): kullanılmayan `YakindaSayfasi`, 3 frontend sabiti/fonksiyonu, Stepper "Yakında" rozeti,
  `AkademikYil.Sonraki`, 10 gereksiz using; `dotnet format` (migration'lar hariç). Gerekçeli liste ve "emin değilim" listesi `docs/ozet.md`'de.
- Yeni belgeler: `docs/VERITABANI.md` (tablolar, ilişkiler, mermaid, psql/DBeaver), `docs/NASIL-CALISIR.md` (kuralların kodda nasıl uygulandığı);
  README'de belge listesi; GEREKSINIMLER §9.3 güncellendi.
- Testler: birim 646, entegrasyon 67, Vitest 148; build 0 uyarı, lint temiz. CI (backend, frontend, Docker duman testi) geçti.
- Demo verisi yedek alınarak yeniden kuruldu (`../sds-yedekler/sds-20261209-152417.sql`; BIL301 dolu, MAT102 canlı sunum için boş), Docker yeniden derlendi.
- PR #14 main'e merge edildi, main'e **`v1.0`** etiketi kondu.

### Bilinen eksikler / notlar
- `docs/ozet.md`'deki "emin değilim" listesindeki Domain üyeleri yalnız testlerde kullanılıyor; istenirse testleriyle birlikte kaldırılabilir.
- TF-BM-SBA-01 hücre yerleşimi hâlâ açıklamaya göre (`[AÇIK]`, gerçek şablon gelince uydurulacak).
- Yapay zeka servisi yer tutucu ("Yakında").

### Sonraki adım
v1.0 teslim edildi. Yeni istekler main'den açılacak yeni branch'lerde.

## Aşama 12a – Roller, bölüm, yardımcı, dekanlık, güvenli şifreler (`asama-12a-roller`)

Kaynak: `docs/GEREKSINIMLER-v2.md` §1–§2.

### Yapılanlar
- Roller `[Flags] Rol`: Dekanlik=1, OgretimElemani=2, BolumBaskani=4, Yardimci=8 (eski Admin → Dekanlık, Öğretim Üyesi → Öğretim Elemanı).
- `Fakulte`, `Bolum`, `Kullanici.BolumId`, `Ders.BolumId`, `ders_yardimcilari`; migration `RollerVeBolumler` mevcut veriyi "Teknoloji Fakültesi / Bilgisayar Mühendisliği"ne taşır.
- Akademik dönem durumu Açık / Kapalı / Arşiv. Dönemi Dekanlık açar, kapalı dönemde ders eklenmez, arşiv salt okunur (değişiklik istekleri 409).
- Rastgele 14 karakterlik geçici şifre (yalnız bir kez gösterilir). Şifre talepleri: öğretim elemanı/yardımcı → bölüm başkanı, bölüm başkanı → Dekanlık.
- Yetki sunucuda: `DersErisimHandler` (eğitmen ya da yardımcı), `DersSorumlusu` (yalnız eğitmen), `BolumErisimHandler`. `YetkiTestleri` her rol için 403'leri sınar.
- Arayüz: üst çubukta çalışma alanları (Derslerim / Bölüm Yönetimi / Dekanlık). Dekanlık: Bölümler, Akademik Dönemler, Şifre Sıfırlama, Notlandırma, Optik Form.
  Bölüm başkanı: Bölüm Dersleri, Bölüm Kullanıcıları, Şifre Sıfırlama. Öğretim elemanı: ders sayfasında Yardımcılar kartı. Arşiv dönemde salt okunur bant.
- Ders açma/düzenleme/silme yalnız bölüm başkanında. `demo-veri-hazirla.sh` yeni akışla (Dekanlık dönem açar → başkan ders ekler → hoca yardımcı atar).
- Testler: birim 656, entegrasyon 74, Vitest 166. Headless tarayıcıyla dört rolün ana ekranları ve yasak yollardan yönlendirme denendi, konsol hatasız.

### Bilinen eksikler
- Toplu hesap açma (Excel + geçici şifre listesi) Aşama 13'teki veri aktarımına bırakıldı.

### Sonraki adım
Aşama 12b: işlem kayıtları, rapor gönderme, GANO'nun kaldırılması, iyi/orta/kötü kağıtlar.

## Aşama 12b – İşlem kayıtları, rapor gönderme, GANO'nun kaldırılması, İOK kağıtlar (`asama-12b-kayit-rapor`)

Kaynak: `docs/GEREKSINIMLER-v2.md` §3–§6.

### Yapılanlar
- **GANO kaldırıldı** (§5): GANO yükleme, sütunlar, eşik ve "Geçti/Kaldı (GANO)" durumları gitti; DC alan öğrenci her zaman Şartlı.
  Migration `GanoKaldirildi` `ogrenci_ganolari` tablosunu siler; eski kayıttaki GANO eşiği okunurken yok sayılır. Dönem Excel'inde GANO sütunu yok.
- **İşlem kayıtları** (§3): veri değiştiren her uç `[Islem]` ile işaretli, global filtre başarılı isteği kullanıcı, o anki rol, bölüm, ders, sınav ve
  istek içeriğiyle (şifre hariç) `islem_kayitlari`'na yazar; giriş ve çıkış dahil. Dekanlık tümü, başkan bölümü, öğretim elemanı kendi + yardımcıları,
  yardımcı kendini görür. Ekran: Dekanlık › İşlem Kayıtları, Bölüm Yönetimi › İşlem Kayıtları, kullanıcı menüsü › İşlem Kayıtlarım; filtreler ve Excel.
- **Rapor gönderme** (§4): sınav analizi ve dönem değerlendirmesi için Taslak → Gönderildi → (Revizyon İstendi → Taslak); durum geçmişi saklanır.
  Ders sayfasında Raporlar kartı (yalnız eğitmen gönderir), Bölüm Yönetimi › Raporlar (salt okunur görüntüleme, açıklamalı revizyon), Dekanlık › Raporlar.
  Gönderilmiş raporun sınavı değişince rapor kendiliğinden Taslak'a döner (dönem değerlendirmesi her sınav değişikliğinde).
- **İyi / orta / kötü kağıtlar** (§6): her gruptan 1–10 kağıt (varsayılan 1), eşitlikte küçük numara; çoktan seçmelide cevap, doğru şık, D/Y/B ve puan.
  Analiz ekranında bölüm, TF-BM-SBA-01 İOK Kağıt sayfası seçime göre, ayrı İOK Excel'i.
- Belgeler: `VERITABANI.md` (12a ve 12b tabloları, sayı kodları), `NASIL-CALISIR.md` (bölüm 12 ve 13), README demo senaryosu.
- Testler: birim 680, entegrasyon 77, Vitest 175. Headless tarayıcıda hoca (Raporlar kartı, İOK bölümü), başkan (rapor listesi, salt okunur analiz,
  revizyon isteği) ve Dekanlık (raporlar, işlem kayıtları) denendi; konsol hatasız.

### Bilinen eksikler / kararlar
- İOK kağıt sayısı kaydedilmez, adres çubuğunda (`?kagit=n`) taşınır; resmi form ve ayrı Excel aynı değeri kullanır.
- İOK grupları örtüşebilir (küçük sınıfta aynı öğrenci iki grupta görünebilir); gereksinim ayrık seçim istemiyor.
- Sınav tarihi değişikliği de raporu taslağa döndürür (tarih TF-BM-SBA-01'de yazılı).

### Sonraki adım
Aşama 14: yapay zeka (Gemini), testlerde sahte servisle. Aşama 13 (Bologna aktarımı) veri biçimi gelince.


## Aşama 14 – Yapay zeka (Google Gemini) (`asama-14-yapay-zeka`)

Kaynak: `docs/GEREKSINIMLER-v2.md` §8.

### Yapılanlar
- **Servis:** `IYapayZekaServisi` dört işe göre yeniden tanımlandı; `GeminiYapayZekaServisi` (`generateContent`, JSON şemalı yanıt, PDF satır içi,
  DOCX metni) ve anahtar yokken `BosYapayZekaServisi`. Anahtar ve model yalnız `YapayZeka__ApiKey` / `YapayZeka__Model` ortam değişkenlerinden;
  koda, depoya ve loga girmez. Hata (yapılandırılmamış, kota, zaman aşımı, bozuk yanıt) 503 ve Türkçe mesaj olur, manuel yollar çalışır.
- **(a) Soru kitapçığından anahtar:** cevap anahtarında 4. sekme "Soru Kitapçığından (Yapay Zeka)". PDF/DOCX (≤15 MB) okunur, sorular, şıklar, doğru
  cevap ve puan düzenlenebilir önizlemede gelir (okunamayan soru vurgulu). "Onayla ve Anahtara Aktar" metinleri kaydeder, cevapları forma aktarır.
- **(b) Kitapçık eşleme:** "Yapay Zekayla Öner" B/C/D sorusunun A karşılığını ve şık eşlemesini önerir. Şık eşlemesi elle de girilebilir; tüm
  sorularda girilirse şık analizi A adlarıyla birleşir.
- **(c) Soru–çıktı önerisi:** öğrenme çıktıları adımında birincil/ikincil çıktı ve gerekçe; satır satır kabul/düzenleme, "Matrise Ekle".
- **(d) Sınavın Değerlendirmesi:** analiz ekranında kart; yapay zeka toplu sonuçlardan taslak üretir, öğretim elemanı düzenleyip kaydeder,
  metin TF-BM-SBA-01'e yazılır. Okuyucu (başkan, Dekanlık) kaydedilmiş metni görür.
- Öğrenci adı/numarası Gemini'ye gitmez; her çağrı (başarısız olsa da) model adıyla işlem kaydına yazılır.
- Migration `YapayZekaAlanlari`: `sinavlar.KitapcikMetinleri`, `sinavlar.Degerlendirme`, `sinav_kitapcik_eslemeleri.SikEslemeleri`.
- Testler gerçek API'yi çağırmaz: birim (sahte HTTP + kaydedilmiş yanıtlar), entegrasyon (`SahteYapayZeka`). Birim 714, entegrasyon 80, Vitest 181.
  Headless tarayıcıda yerel sahte Gemini sunucusuyla dört akış uçtan uca denendi; konsol hatasız.

### Bilinen eksikler / kararlar
- Varsayılan model `gemini-flash-latest` takma adıdır (Google güncel Flash modeline yönlendirir); kesin sürüm için `YapayZeka__Model` verilir.
  Gerçek anahtarla deneme yapılmadı (bu aşamada istenmedi); istek biçimi Gemini REST belgesine göre, yanıt örnekleri elle kaydedildi.
- Taranmış (görüntü) PDF'leri Gemini okur; DOCX'teki resimler gönderilmez (yalnız metin).
- Çıktı önerisi açık uçlu sınavda yok (soru metni yüklenmiyor); değerlendirme taslağı iki türde de var.
- Kitapçık metinleri yalnız taslak sınavda kaydedilir; değerlendirme yalnız tamamlanmış sınavda.

### Sonraki adım
Aşama 13 (Bologna aktarımı) veri biçimi gelince; canlıya alma ayrıca planlanacak.

## Aşama 15 – Rol turları, temiz kurulum, canlıya alma hazırlığı (`asama-15-tur-kurulum-canli`)

Kaynak: `docs/GEREKSINIMLER-v2.md` §9–§10.

### Yapılanlar
- **Rol turları** (§9): driver.js ile dört tur (öğretim elemanı, yardımcı, bölüm başkanı, Dekanlık). Çalışma alanının giriş sayfası
  (`/dersler`, `/bolum/dersler`, `/yonetim/bolumler`) ilk açıldığında o rolün turu bir kez açılır; görülme durumu tarayıcıda kullanıcı ve tur
  bazında (`sds.tur.<kullanıcı>.<tur>`) saklanır. Kullanıcı menüsünde **Turu Başlat** bulunulan alanın turunu yeniden açar.
  Metinler tek dosyada (`features/tur/turMetinleri.ts`); bilgi kutularıyla aynı kurallar ortak `lib/yazimKurallari.ts` ile testte denetlenir.
  Hedefler `data-tur` öznitelikleriyle işaretli; sayfada olmayan hedef ortada gösterilir, çalışma alanı adımı tek rollü kullanıcıda atlanır.
  driver.js ayrı parça olarak yalnız tur açılırken yüklenir (ana paket büyümedi).
- **Temiz kurulum** (§10): `Tohumlama__DemoVeri` varsayılanı `false`. Kullanıcısız veritabanında yalnız Dekanlık ve Bilgisayar Mühendisliği
  bölüm başkanı açılır; e-posta ve geçici şifre `Tohumlama__{Dekanlik,BolumBaskani}{Eposta,Sifre}` değişkenlerinden okunur (şifre en az 12
  karakter, harf ve rakam), ilk girişte şifre değiştirme zorunlu. Eksik/hatalı değerde API açılmaz ve eksikleri listeler. Kullanıcısı olan
  veritabanına dokunulmaz. Demo hesapları yalnız `demo-baslat.sh` ve `demo-veri-hazirla.sh` ile (`Tohumlama__DemoVeri=true`).
  Eski `Tohumlama__DemoHesaplar` kaldırıldı.
- **Canlıya alma hazırlığı** (§10): kök `Dockerfile` tek imaj üretir (Vite derlemesi `wwwroot`'a, API `ArayuzSunucusu` ile sunar: statik dosya,
  `/assets` için uzun önbellek, `index.html` no-cache, SPA yönlendirmesi, bilinmeyen `/api` 404, yalnız arayüz dosyalarında sıkıştırma).
  `PORT` verilirse o port dinlenir. nginx ve iki ayrı Dockerfile kaldırıldı; `docker-compose.yml` artık `db` + `uygulama`.
  `render.yaml` (Frankfurt, free, `/api/saglik`, `autoDeploy: false`, gizli değerler `sync: false`, JWT anahtarı Render üretir).
  `BaglantiDizesi.Normallestir`: Neon'un `postgresql://...?sslmode=require&channel_binding=require` adresini Npgsql biçimine çevirir.
  README'de adım adım canlıya alma ve ortam değişkenleri tablosu.
- CI Docker işi: tek imaj, temiz kurulum (başlangıç hesapları şifre değiştirmeli, demo hesabı 401), SPA yolu, `/api` 404 ve `PORT=10000` ile açılış.
- Testler: birim 718, entegrasyon 88, Vitest 272. Tek imaj yerelde ayrı bir PostgreSQL konteyneriyle denendi (demo veritabanına dokunulmadı);
  headless tarayıcıda dört rolün turu, yenilemede tekrar açılmaması, menüden başlatma ve temiz kurulumda ilk giriş → şifre değiştirme → tur akışı denendi, konsol hatasız.

### Bilinen eksikler / kararlar
- Gerçek canlıya alma yapılmadı (hesaplar açılınca birlikte yapılacak). Neon'a gerçek bağlantı denenmedi; `sslmode=verify-full` o sırada denenecek.
- Tur görülme durumu sunucuda değil tarayıcıda: başka bir tarayıcıdan ilk girişte tur yeniden açılabilir.
- Başlangıç bölüm başkanı yalnız Bölüm Başkanı rolüyle açılır; ders de verecekse Bölüm Kullanıcıları sayfasından kendi hesabına Öğretim Elemanı rolü ekler.

### Sonraki adım
Canlıya alma (Render + Neon hesapları açılınca), Aşama 16 (kılavuz ekran görüntüleri; Playwright'ta turlar `localStorage`'a görüldü kaydı yazılarak kapatılabilir).

## Aşama 15b – Gemini'nin gerçek anahtarla denenmesi (`asama-15b-gemini-deneme`)

**Durum:** tamamlandı (2026-12-13).

### Deneme
Docker'daki tam sistemde (`docker compose up --build`, demo veritabanı, model `gemini-flash-latest`), BIL301'de geçici bir Bütünleme sınavı
açılıp dört özellik uçtan uca denendi, sonra sınav silindi. `gercek-veri/` altında kitapçık olmadığı için `tools/ornek-veri/kitapcik/`
altında cevap anahtarıyla uyumlu 25 soruluk A ve B kitapçıkları (PDF, DOCX; öğrenci ve cevaplı nüsha) üretildi.

| Özellik | Sonuç | Süre |
|---|---|---|
| (a) Kitapçıktan anahtar: A/B × PDF/DOCX, cevaplı nüsha | 4 dosyanın hepsinde 25/25 soru, şık, doğru cevap ve puan birebir doğru | 22–67 sn |
| (a) Cevapsız öğrenci nüshası | Sorular ve şıklar doğru, doğru cevaplar uydurulmadı (boş) | 54 sn |
| (b) A/B soru + şık eşleme | Önce: sorular 25/25, şıklar 22/25 (3 soruda iki şık yer değiştirmişti). Düzeltmeden sonra: 25/25, yapay zekasız | 21 sn → 0,5 sn |
| (b) Metni farklılaştırılmış 2 soru (yedek yol) | İkisi de doğru soruya eşlendi; şıkkı değişen soruda şık eşlemesi boş bırakıldı | 38 sn |
| (c) Soru–çıktı önerisi | 23 soruda makul öneri; 19 ve 24 (genel O gösterimi, Fibonacci) için "iki çıktıya da tam uymuyor" gerekçesi | 15–33 sn |
| (d) Değerlendirme taslağı | Tüm sayılar analizle aynı (ortalama, başarı oranı, soru ve şık oranları, ÖÇ başarıları) | 24 sn |

Bir kez Gemini 503 (yoğun), bir kez okunamayan yanıt geldi; ikisi de yeniden denemede geçti.

### Yapılan düzeltmeler
- **Kitapçık eşlemesi metinden:** onaylı metinleri birebir aynı (büyük/küçük harf ve boşluk farkı hariç) soru ve şıklar kesin eşlenir
  (`MetinEslestirici`); servise yalnız kalan sorular ve kullanılmamış A soruları gider. Hepsi kesinse servis çağrılmaz.
- **Geçici hatada yeniden deneme:** 500/502/503/504'te 3 sn sonra bir kez.
- **Çıktı önerisi:** gerekçe zorunlu; çıktısız öneri gerekçesiyle tabloda kalır, işaretsiz gelir ve matrise eklenmez.
- **Kitapçık okuma uyarıları:** sorunsuz okunan şeyler (sayfaya taşan şık, cevabın nereden okunduğu) uyarı olarak yazılmaz.
- **Tanı logu:** çözülemeyen yanıtta içerik değil, yalnız bitiş nedeni, metin uzunluğu ve JSON hatasının yeri loglanır.
- Anahtar hiçbir dosyaya, loga ya da commit'e yazılmadı (depo, çıktılar ve konteyner logu tarandı).

## Aşama 13 – Bologna ders verisi aktarımı (`asama-13-bologna`)

**Durum:** tamamlandı (2026-12-13). Gerçek Bologna biçimi gelmediği için GEREKSINIMLER-v2 §7'deki Excel şablonuyla.

### Yapılanlar
- **Kaynak arayüzü:** `IDersVeriKaynagi` (okuma) ve `IDersVeriSablonu` (boş şablon); ilk uygulama `ExcelDersVeriKaynagi`. Sayfa ve sütun adları
  büyük/küçük harf, Türkçe karakter ve boşluktan bağımsız; sütun sırası serbest; hatalar sayfa + satır numarasıyla.
- **Karşılaştırma** (`AktarimKarsilastirici`, saf, birim testli): dersler (kod + dönem), çıktılar (ders kodu + sıra; sırasız elle girilmiş aynı
  metin kimliğini korur), personel (e-posta; başka bölümdeki kişi hata), atamalar (rol denetimi, aynı derste hem eğitmen hem yardımcı olamaz).
  Durumlar: yeni / değişen / aynı / kaynakta yok / atlanacak.
- **Uygulama** (`DersAktarimServisi`): tek `SaveChanges`; hesap açma (`BolumServisi.HesapAcAsync`, rastgele şifre, ilk girişte değiştirme),
  ders açma ve güncelleme (kredi/AKTS yeni alanlar), çıktı ekleme ve güncelleme (sıra ve sürüm yeni alanlar), eğitmen ve yardımcı atama.
  Önizlemenin parmak izi uyuşmazsa reddedilir. İşlem kaydı: `DersAktarimi` (özet sayılarla).
- **Tek seferlik şifre listesi:** `GeciciSifreListesiRaporu`; yanıtta base64 Excel, sunucuda saklanmaz.
- **Arayüz:** Bölüm Dersleri › "Bologna'dan Ders Verisi Aktar" (`/bolum/dersler/aktarim`): şablon indirme, yıl seçimi, yükleme, dört bölümlü
  özet kartları, filtreli tablolar, hata ve uyarılar, onay penceresi, sonuç ve şifre listesi. Bilgi metni ve bölüm başkanı turuna bir adım eklendi.
- "Getir" listesi Bologna çıktılarını (kullanılmamış olsalar da) sırasıyla ilk gösterir.
- Örnek dolu şablon: `tools/ornek-veri/bologna/ornek-ders-verisi.xlsx` (`dotnet run -- bologna`).
- Migration `BolognaAktarimi`: `dersler.Kredi`, `dersler.Akts`, `ogrenme_ciktilari.Sira`, `ogrenme_ciktilari.Surum`.
- Testler: birim +14 (karşılaştırma 8, Excel okuyucu 6), entegrasyon +3 (uçtan uca, hatalı dosya, yetki), Vitest +3.
- Demo veritabanında tarayıcıyla denendi (önce yedek alındı): 3 ders açıldı, 2 güncellendi, 18 çıktı, 4 hesap, 6 atama; şifre listesi indi.

### Bilinen eksikler / kararlar
- "Tür" sütunu öğretim türü (NÖ/İÖ/NÖ+İÖ) olarak yorumlandı (resmi formdaki alan). Zorunlu/seçmeli bilgisi tutulmuyor.
- Sınıf, yarıyıldan hesaplanır (⌈yarıyıl/2⌉).
- Aktarım hiçbir şeyi silmez; "kaynakta yok" yalnız bilgidir. Silme ve atama kaldırma Bölüm Dersleri ekranından elle yapılır.
- Dönemi açılmamış ya da kapalı dönemin dersleri atlanır (uyarıyla), çıktıları yine uygulanır.
- Pasif bir hesap kaynakta varsa aktifleştirilmez, uyarı verilir.

### Sonraki adım
Gerçek Bologna biçimi gelince `IDersVeriKaynagi`'nin yeni uygulaması (dosya ya da servis) ve DI kaydının değişmesi.

## Aşama 16 – Kullanım kılavuzları (`asama-16-kilavuz`)

**Durum:** tamamlandı (2026-12-13).

### Yapılanlar
- Demo verisi `demo-veri-hazirla.sh --docker` ile yedek alınarak yeniden kuruldu, ekran görüntüleri Playwright (headless Chromium, 1280×800) ile alındı:
  `docs/kilavuz/ekranlar/` (4 rol, 50'ye yakın ekran: giriş, ilk şifre, şifremi unuttum, tur, iki sınav türünün 5 adımı, cevap anahtarı
  giriş yolları ve yapay zeka, analiz, dönem değerlendirme, bölüme gönderme, bölüm dersleri, Bologna aktarımı, kullanıcılar, şifre talepleri,
  raporlar ve revizyon, işlem kayıtları, Dekanlık ekranları, notlandırma, optik form). Çekimden sonra demo verisi yeniden temiz kuruldu.
- Her rol için ayrı kılavuz (`docs/kilavuz/kilavuz-{dekanlik,bolum-baskani,ogretim-elemani,yardimci}.md`): amaç, işlem sırası, giriş ve ilk
  şifre değiştirme, ekran ekran işlemler, düğme tabloları, dikkat edilecekler, olası hata mesajları (sunucudaki gerçek metinlerle) ve çözümleri.
  Ortak bölüm (giriş, şifre, ekran düzeni, çıkış) her kılavuzda tekrarlanır, her kılavuz tek başına okunabilir.
- Word sürümleri (`.docx`, görseller gömülü, içindekiler, çerçeveli tablolar): `tools/kilavuz/docx_uret.py` (pandoc + python-docx).
- Ekran görüntüsü betikleri `tools/kilavuz/` altında, yeniden çekim adımları `tools/kilavuz/README.md`'de.

### Bilinen eksikler
- Word dosyaları LibreOffice/Word'de açılarak gözle denetlenmedi (makinede yok). Yapı python-docx ile denetlendi: tüm görseller gömülü, tablolar ve başlıklar yerinde.
- Ekranlar değişirse görüntüler betiklerle yeniden alınmalıdır.

## Aşama 17 – Bologna sitesinden otomatik ders verisi (`asama-17-bologna-web`)

**Durum:** tamamlandı, **merge edilmedi** (kullanıcı onayı bekliyor, 2026-12-14).

### Yapılanlar
- **Site incelemesi:** `https://bologna.selcuk.edu.tr` giriş gerektirmeyen sayfaları. Lisans birim listesi `/tr/partialBirimListele/?id=lisans`
  (fakülte › bölüm › program, program kodu adreste), program dersleri `/tr/Dersler/{program}` (yarıyıl başlıklı tablolar: kod, ad, AKTS, tür,
  koordinatör, ayrıntı kimliği), ders ayrıntısı `/Home/IDersAyrinti?id=..&lang=tr&programId=..` (yarıyıl, kod, teorik/uygulama saati, AKTS,
  öğretim üyeleri, ders öğrenme çıktıları). Sitede ulusal kredi, öğretim türü ve e-posta yok. `robots.txt` yok.
- **Kaynak arayüzü genişletildi:** `IDersVeriKaynagi.OkuAsync(DersKaynagiIstegi, IProgress<KaynakIlerlemesi>?)`, `Kod` (`excel`, `bologna-web`).
  `DersVerisi`'ne isteğe bağlı `Hocalar` (adla bilinen hocalar), `Uyarilar`, `Etiket`. Excel kaynağı aynen çalışır.
- **`BolognaWebDersVeriKaynagi` + `BolognaSayfalari`** (AngleSharp 1.11.1): program addan bulunur ya da `Bologna__Programlar__<bölüm>` ayarından;
  aynı anda en fazla 3 istek (`SemaphoreSlim`), istek başına 20 sn zaman aşımı, bir yeniden deneme; site erişilemezse Excel öneren Türkçe hata;
  ayrıntısı alınamayan ders hata olarak bildirilir (uygulamayı engeller). Yarıyıl tek → Güz, çift → Bahar. Hoca: "Öğretim Elemanı" satırları,
  yoksa koordinatör.
- **`HocaEslestirici`** (saf): unvanı atılmış, Türkçe harfleri sadeleşmiş tam adla bölüm kullanıcılarına eşleştirme. Tek eşleşme → derse atama
  (kişinin bilgisi değişmez); yok ya da birden çok → "e-posta gerekli", hesap açılmaz. `HocaAdi.Ayristir` unvanı düzgün yazar ("Doç. Dr.").
- **Arka plan okuma:** `IKaynakOkumaIsleri` (bellek içi, bölüm başına tek çalışan okuma, 30 dk saklama, 10 dk üst sınır).
  Uçlar: `POST ders-aktarimi/bologna`, `GET ders-aktarimi/bologna/{isId}?yil=` (ilerleme + önizleme), `GET .../eksik-eposta-sablonu`,
  `POST .../uygula` (işlem kaydı: "Ders verisi Bologna sitesinden aktarıldı").
- **Excel şablonu:** DersAtamaları'na isteğe bağlı "Ad Soyad" sütunu; e-posta hücresi boşsa kişi adından Personel sayfasında bulunur.
  `IDersVeriSablonu.Doldurulmus` ile "Eksik E-postaları Excel ile Tamamla" dosyası.
- **Arayüz:** aktarım sayfasında "Bologna Sitesinden / Excel Şablonundan" seçimi, "Seçmeli dersleri de al", ilerleme çubuğu
  ("x / y ders kontrol edildi"), hata + "Excel Şablonuyla Aktar", eşleşen hoca sayısı, "E-posta gerekli" kartı ve şablon indirme. Bilgi metni ve tur adımı güncellendi.
- **Testler:** birim +24 (kaydedilmiş, kısaltılmış ve hoca adları sahteleştirilmiş HTML'lerle ayrıştırma ve kaynak: eşzamanlılık ≤ 3,
  yeniden deneme, erişilemezlik, bozuk ayrıntı, ayardan program; hoca adı/eşleştirme; eksik e-posta şablonunun gidiş-dönüşü; arka plan işleri),
  entegrasyon +2 (sahte Bologna kaynağıyla uçtan uca ve hata/bölüm ayrımı), Vitest +1. Toplam: 765 / 94 / 281.
- **Docker demoda gerçek siteyle denendi** (önce yedek): zorunlu 44 ders ~70 sn, seçmeliler dahil 118 ders ~178 sn; ayrıntılar `docs/ozet.md`.
  Deneme sonrası demo veritabanı deneme öncesi yedeğe döndürüldü.

### Bilinen eksikler / kararlar
- Ulusal kredi ve öğretim türü sitede yok, boş gelir (sistemdeki değer korunur). Teorik/uygulama saati okunuyor ama sistemde alanı yok.
- Ders adları Bologna'daki gibi büyük harfle gelir.
- Eşleştirme yalnız tam ad (unvan ve Türkçe harf farkı gözetmeden); benzer ad (yazım farkı) eşleşmez, "e-posta gerekli"ye düşer.
- Okuma işleri bellekte; uygulama yeniden başlarsa okuma yeniden yapılır.
- Bahar dönemi kapalıyken Bahar derslerinin öğrenme çıktıları yine kataloğa eklenir (Aşama 13 davranışı).

### Sonraki adım
Kullanıcı onayıyla push, PR, CI ve merge. Kılavuz ve teslim e-postası bilinçli olarak değiştirilmedi.

