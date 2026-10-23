# Aşama 3 özeti – Dersler

Branch: `asama-3-dersler` → `main` (merge edildi).

## Teslim durumu
| Adım | Sonuç |
|---|---|
| Arka plandaki sunucular | ✅ durduruldu (API 5080 ve Vite 5173 kapalı) |
| Push | ✅ `origin/asama-3-dersler` |
| PR | ✅ [#4](https://github.com/Leidensie/sinav-degerlendirme-sistemi/pull/4) |
| CI (PR) | ✅ Backend (build + test) ve Frontend (lint + test + build) geçti |
| Merge | ✅ 2026-10-23, merge commit `4942ad8` |
| CI (main, merge sonrası) | ✅ [başarılı](https://github.com/Leidensie/sinav-degerlendirme-sistemi/actions/runs/39986454752) |
| Yerel | `main`'e geçildi, güncel |

## Kontrol sonuçları (yerel)

| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| `dotnet test` (birim) | ✅ 249/249 (önceki 176 + 73 yeni) |
| `dotnet test` (entegrasyon, Testcontainers) | ✅ 21/21 (önceki 11 + 10 yeni) |
| `npm run lint` | ✅ temiz |
| `npm test` (Vitest) | ✅ 13/13 (önceki 4 + 9 yeni) |
| `npm run build` | ✅ |
| Playwright uçtan uca (ayrı `sds_e2e` veritabanı, sonra silindi) | ✅ pano, yeni ders, tekrar eden kod, geçmiş yıl, ders sayfası, menü, format seçimi, başka hocanın erişimi, yalnız admin, mobil görünüm; 2. turda ASCII kod, rakamlı kod, düzenleme, silme (3 kez) |
| `DersKoduAscii` migration'ı (geçici veritabanı, çakışan örnek veri) | ✅ `BİL301`/`BIL301` aynı dönemde çakışıyor → ikisi de olduğu gibi kaldı; `ÇEV 101` → `CEV 101`, diğer dönemdeki `BİL301` → `BIL301` |

## Commit'ler
1. `feat(dersler)`: akademik yıl/dönem, ders ve eğitmen kuralları, ders servisi ve depoları (+ migration `Dersler`)
2. `feat(api)`: ders uçları ve `DersErisimHandler`
3. `fix(auth)`: elle çıkışta geri dönüş adresi taşınmıyor
4. `feat(dersler)`: ders panosu, yıl seçici, yeni ders, ders sayfası ve ortak bileşenler
5. `docs`: ILERLEME.md ve bu özet
6. `feat(dersler)`: ders kodu ASCII'ye çevriliyor, ders düzenleme ve sınavsız ders silme (backend + `DersKoduAscii` migration'ı)
7. `feat(dersler)`: ders düzenleme ve silme pencereleri, ASCII ders kodu (frontend)
8. `fix(dersler)`: silinen ders panoya dönüşte bir an görünmüyor
9. `docs`: 2. tur değişiklikleri
10. `fix(dersler)`: Yeni Ders Ekle penceresi her açılışta boş başlıyor

## Yapılanlar (kısa)
- **Akademik yıl/dönem**: `2026-2027` + Güz/Bahar. Güncel yıl ve dönem bugünün tarihinden (Türkiye saati) hesaplanıyor. Dönem kaydı ilk ders eklenirken oluşuyor.
- **Ders panosu**: yıl seçici (güncel yıl, önceki 4 yıl ve dersiniz olan bütün eski yıllar), Güz/Bahar bölümlerinde ders kartları, boş durum, geçmiş yılda bilgi kutusu.
- **Yeni ders**: kod, ad, dönem, öğretim türü (NÖ/İÖ/NÖ+İÖ, isteğe bağlı) ve sınıf (isteğe bağlı). Ders seçili yıla ekleniyor, ekleyen kişi eğitmen oluyor.
- **Ders sayfası**: breadcrumb ve 4 kart. Vize, Final ve Bütünleme kartlarında menü var (Yeni Sınav Girişi → Çoktan Seçmeli / Açık Uçlu seçimi). Dönem Değerlendirme kartı, kural sağlanmadığı için kapalı ve nedeni yazıyor.
- **Eğitmen yetkisi**: `DersErisimHandler`, ders erişiminin denetlendiği tek yer. Yalnızca dersin eğitmeni erişebiliyor. Başkasının dersi ile var olmayan ders için aynı 403 dönüyor.
- **Ek düzeltme**: Aşama 1'den kalan bir hata vardı: "Çıkış Yap"tan sonra aynı sekmede başka bir kullanıcı giriş yapınca öncekinin son sayfasına gidiyordu. Düzeltildi. Oturumun süresi dolduğunda ise eskisi gibi aynı sayfaya dönülüyor.

## Kararlar (onaylandı)
1. Bir dönemde aynı kodla tek ders; ikinci hoca yöneticiden eğitmen olarak eklenmesini ister.
2. **(2. turda değişti)** Ders kodunda Türkçe harfler ASCII karşılığına iner ve büyük harfe çevrilir (ı/i/İ → I, ş → S, ğ → G, ü → U, ö → O, ç → C):
   `bil301`, `BİL301`, `BIL301` aynı koddur. Yalnızca rakamdan oluşan kodlar (`3301258`) da geçerli. Önceden `BİL301` biçiminde kaydedilmiş
   kodlar `DersKoduAscii` migration'ıyla dönüştürülür; aynı dönemde dönüşünce çakışacak iki ders varsa (biri `BİL301`, biri `BIL301`) ikisi de olduğu gibi bırakılır.
3. Takvim: Eylül–Ocak Güz, Şubat–Ağustos Bahar; seçicide gelecek yıl yok.
4. Öğretim türü ve sınıf isteğe bağlı, sınıf 1–6.
5. Yalnız admin ders uçlarına erişemez.

## 2. turda eklenenler
- **Ders düzenleme** (`PUT /api/dersler/{dersId}`, "Dersi Düzenle" penceresi): ad, öğretim türü, sınıf. Kod ve dönem salt okunur gösterilir; istekte gönderilse bile değişmez.
- **Ders silme** (`DELETE /api/dersler/{dersId}`, "Dersi Sil" + onay penceresi): yalnızca derste hiç sınav kaydı yoksa. Sınav varsa düğme pasif ve
  sunucu da reddeder ("Bu derste sınav kaydı (…) olduğu için ders silinemez. Önce sınavları silin."). Silinince dersin yılındaki panoya dönülür.
  Sınav varlığı Aşama 4'te geleceği için kural `IDersSinavSorgusu` arkasında; şimdilik her ders "sınavsız" sayılıyor, kural birim testlerinde sahte sınav verisiyle doğrulanıyor.
- Düzenleme ve silme de `DersErisimHandler`'dan geçiyor: başka öğretim üyesi 403 alır.

## 3. turda değişen
- Yeni Ders Ekle penceresi her açılışta tamamen boş: örnek (placeholder) metin yok, Dönem de önceden seçili değil (artık seçilmesi zorunlu, "Dönem seçiniz.").
  Öğretim Türü ve Sınıf da boş görünür (boş = belirtilmedi). Pencere hangi yolla kapanırsa kapansın (Vazgeç, ✕, Esc, dışarı tıklama, başarılı kayıt) ve her açılışta form sıfırlanır.
  Dersi Düzenle penceresinde boş seçenek "Belirtilmedi" yazmaya devam ediyor.

## Bilinen eksikler
- Ders kodu ve dönemi değiştirilemez (yanlışsa ders silinip yeniden açılır).
- Silme dersin herhangi bir eğitmenine açık.
- Derse eğitmen ekleme/çıkarma Aşama 10'da.
- Sınav kaydı henüz yok: Sınavı Düzenle ve Analiz pasif, Dönem Değerlendirme her zaman kapalı. Yeni Sınav Girişi şimdilik bir yer tutucu sayfaya gidiyor (sihirbaz Aşama 4'te).
- Takvim kuralı kodda sabit; istenirse `SistemAyari`'na taşınabilir.

## Elle deneme listesi
Hazırlık:
```bash
docker compose up -d db
cd backend && dotnet run --project src/Sds.Api      # migration 'Dersler' kendiliğinden uygulanır
cd frontend && npm run dev                          # http://localhost:5173
```

| # | Adım | Beklenen |
|---|---|---|
| 1 | `hoca@selcuk.edu.tr` / `hoca10003*` ile giriş | `/dersler`; yıl seçicide `2026-2027 (güncel)`; "2026-2027 akademik yılında dersiniz yok." |
| 2 | **+ Yeni Ders Ekle** → boşken **Dersi Ekle** | Pencere tamamen boş açılır (örnek metin ve varsayılan seçim yok); "Ders kodu giriniz.", "Ders adı giriniz.", "Dönem seçiniz." |
| 2b | Alanları doldur → Vazgeç / ✕ / Esc / dışarı tıkla → tekrar aç | Her seferinde tüm alanlar boş, hata mesajı yok |
| 3 | Kod `bil301`, ad `Veri Yapıları`, Dönem `Güz`, Öğretim Türü `NÖ + İÖ`, Sınıf `3` → Dersi Ekle | Toast "BIL301 – Veri Yapıları dersi eklendi"; Güz Dönemi altında kart, `NÖ+İÖ` ve `3. Sınıf` etiketleri |
| 4 | Tekrar Yeni Ders: kod `BİL301` (Türkçe İ ile), ad `Deneme` | Pencerede hata: "2026-2027 Güz döneminde BIL301 kodlu bir ders zaten var. …" (aynı kod sayıldı) |
| 4b | Kod `3301258`, ad `Rakamlı Ders` | Ders eklenir (yalnız rakamlı kod geçerli) |
| 5 | Kod `BIL_301` | "Ders kodu yalnızca harf, rakam, boşluk ve "-" içerebilir." |
| 6 | Kod `MAT102`, ad `Lineer Cebir`, Dönem `Bahar` | Bahar Dönemi altında kart |
| 7 | Yıl seçicide `2024-2025` | Adres `?yil=2024-2025`; "Geçmiş bir akademik yılı (2024-2025) görüntülüyorsunuz."; ders yok |
| 8 | Bu yılda Yeni Ders (`BIL301`, Dönem `Güz`) | Ders eklenir (yıl farklı olduğu için tekrar hatası çıkmaz) |
| 9 | Adres çubuğuna `localhost:5173/dersler?yil=2015-2016` yaz, bir ders ekle, sonra seçiciden güncel yıla dön ve F5 | Seçicide `2015-2016` de listelenir (dersiniz olan eski yıl); seçip o dersi görebilirsiniz |
| 10 | `BIL301` kartına tıkla | Breadcrumb "Sınav Değerlendirme Sistemi › BIL301 – Veri Yapıları"; "2026-2027 Güz Dönemi · NÖ+İÖ · 3. Sınıf"; eğitmen adı; 4 kart |
| 11 | Dönem Değerlendirme kartı | "Kapalı" rozeti, "…Vize + Final ya da Vize + Bütünleme." açıklaması, düğme pasif |
| 12 | Final kartında ⋮ | Yeni Sınav Girişi etkin; Sınavı Düzenle ve Analiz gri, "Henüz sınav girişi yapılmadı." |
| 13 | Yeni Sınav Girişi → **Açık Uçlu** | `/dersler/…/final/yeni?format=acik-uclu`, breadcrumb "… › Final › Yeni Sınav Girişi", yer tutucu metin; "Ders sayfasına dön" çalışır |
| 13b | **Dersi Düzenle** | Kod ve dönem gri (değiştirilemez), ad/öğretim türü/sınıf dolu. Adı `Algoritmalar`, sınıfı `2` yap → Kaydet: toast "Ders bilgileri güncellendi", başlık "BIL301 · Algoritmalar", "… · 2. Sınıf" |
| 13c | Düzenle → adı sil → Kaydet | "Ders adı giriniz."; kaydedilmez |
| 13d | **Dersi Sil** → Vazgeç | Pencere kapanır, ders durur |
| 13e | Rakamlı ders (`3301258`) sayfasında **Dersi Sil** → **Evet, Sil** | Toast "3301258 – Rakamlı Ders dersi silindi", panoya dönülür, kart yok, diğer dersler duruyor |
| 14 | `BIL301` ders sayfasının adresini kopyala; Çıkış Yap → `yonetici.hoca@selcuk.edu.tr` / `yonetici.hoca10002*` | Girişten sonra **kendi** panosuna gelir (öncekinin sayfasına değil); dersi görmez |
| 15 | Kopyalanan adresi aç | "Ders bulunamadı ya da bu derse erişim yetkiniz yok." + "Derslerime dön" |
| 16 | `/dersler/abc` adresini aç | Aynı mesaj |
| 17 | `admin@selcuk.edu.tr` / `admin10001*` ile giriş, `/dersler`'e git | `/yonetim`'e yönlendirilir |
| 18 | Swagger (`http://localhost:5080/swagger`): admin token'ıyla `GET /api/dersler?yil=2026-2027` | 403 |
| 19 | Tarayıcıyı dar pencereye (telefon) küçült | Pano ve kartlar alt alta, taşma yok |

Demo verisini temizlemek için: `docker compose exec db psql -U sds -d sds -c 'TRUNCATE dersler, akademik_donemler CASCADE'`.
