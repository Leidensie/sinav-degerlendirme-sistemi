# Aşama 2 özeti – Örnek veri üretici + dosya okuyucular

Branch: `asama-2-dosya-okuyucular` → `main` (merge edildi).

## Teslim durumu
| Adım | Sonuç |
|---|---|
| Push | ✅ `origin/asama-2-dosya-okuyucular` |
| PR | ✅ [#3](https://github.com/Leidensie/sinav-degerlendirme-sistemi/pull/3) |
| CI (PR) | ✅ Backend (build + test) ve Frontend (lint + test + build) geçti |
| Merge | ✅ 2026-10-23, merge commit `ba05c97` |
| CI (main, merge sonrası) | ✅ [başarılı](https://github.com/Leidensie/sinav-degerlendirme-sistemi/actions/runs/39953407125) |
| Yerel | `main`'e geçildi, güncel |

## Kontrol sonuçları (yerel)

| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| `dotnet test` (birim) | ✅ 176/176 (önceki 50 + 126 yeni) |
| `dotnet test` (entegrasyon, Testcontainers) | ✅ 11/11 |
| `npm run lint` | ✅ temiz |
| `npm test` | ✅ 4/4 |
| `npm run build` | ✅ |

## Kullanıcı kararlarıyla yapılan değişiklikler
1. **Optik formatı**: varsayılan ayar (no 0–8, sınav türü 9, ad 10–30, kitapçık 31, cevaplar 32+) kesinleşti. GEREKSINIMLER §7.1'deki örnek satır
   `2333010141AHMET YILMAZ         AAAEEEABCDD...` olarak düzeltildi; bu satır bir parser testiyle doğrulanıyor.
2. **Eski .xls desteği**: sınıf listesi, puan listesi, ek not ve GANO okuyucuları `.xls` (Excel 97-2003) dosyalarını da okuyor. Dosya imzasına göre
   `.xlsx` ClosedXML ile, `.xls` ExcelDataReader (MIT) ile ortak bir ara tabloya yükleniyor; okuyucuların kendisi biçimden habersiz.
   Üretici `sinif-listesi-eski.xls` dosyasını da üretiyor (NPOI 2.7.6, Apache-2.0). NPOI 2.8 ek bir "OSMF EULA" kabulü istediği için
   o sürümü kullanmadım, 2.7.6'da sabitledim. Testler: 5 `.xls` okuma testi ve üreticinin `.xls` dosyası için gidiş-dönüş testi.
3. **Tekrarlanan numara**: numara ve ad aynıysa tek kayıt sayılıyor ve uyarı veriliyor. Boşluk ve Türkçe büyük/küçük harf farkı yok sayılıyor
   (`Ahmet Yılmaz` = `AHMET  YILMAZ`). Ad farklıysa iki satır numarasını da içeren bir hata veriliyor ve o numaralı kayıtların hiçbiri alınmıyor.
   **Ek kural (sizin kararınızın uzantısı):** puan, ek not ve GANO listelerinde ad aynı ama değer farklıysa (örn. GANO 2,50 ve 3,10) da hata veriliyor,
   çünkü hangi değerin geçerli olduğu bilinemiyor. Optik dosyasında tekrar eden numara şimdilik yalnızca uyarı.
4. OBİS başlıkları ve girmedi işaretleri olduğu gibi kaldı.

## Aşama 2'de yapılanların tamamı
- **Optik parser**: alan konumları yalnızca `OptikFormatAyari`'ndan okunuyor; karakter kodlaması kendiliğinden algılanıyor (UTF-8 BOM'lu/BOM'suz, UTF-16 BOM, Windows-1254).
  Numarası boş kayıtlara `BOS-01`… veriliyor. Cevaplarda A–E dışındakiler boş (`-`) sayılıyor, küçük harf büyüğe çevriliyor. Satır numaralı hata ve uyarılar dönüyor.
- **Sınıf listesi okuyucu**: başlık ilk 15 satırda aranıyor, "Öğrenci No" "No"dan önce geliyor, ad ve soyad birleştiriliyor, baştaki sıfırlar korunuyor, boş satırlar atlanıyor.
- **Puan listesi okuyucu**: PUAN/NOT/SINAVNOTU, S1..Sn, Toplam, ek not şablonu ve GANO okunuyor. Değer sütunu bulunamazsa sütun seçimi isteniyor; toplam uyuşmazsa uyarı veriliyor.
- **`tools/ornek-veri`**: tohumlu sahte veri üretici (12 dosya + `OZET.md`) ve `oku` komutu.
- Ayrıntılar: `docs/ILERLEME.md` › Aşama 2.

## Bilinen eksikler
- Optik ayarı henüz veritabanına (`SistemAyari`) yazılmıyor, okuyucu ayarı parametre alıyor. Kayıt ve yükleme ucu Aşama 4'te, yönetim sayfası Aşama 10'da.
- API ucu ve arayüz yok; elle deneme şimdilik komut satırından.
- `[AÇIK]` OBİS başlık adları, gerçek dosya gelince güncellenecek.
- `.xls`'te formüllü hücrenin yalnızca kayıtlı değeri okunuyor (`.xlsx`'te formül yeniden hesaplanıyor).

## Elle deneme: çalıştırılan `oku` komutları ve sonuçları
Hepsi `tools/ornek-veri` içinde, `dotnet run -- …` ile, 2026 tohumuyla üretilen veride çalıştırıldı. Düzenlenmiş kopyalar (10a, 10b, tekrar, GANO 4,5)
geçici bir ClosedXML programıyla üretildi. **Bütün sonuçlar beklenenle aynı.**

| # | Komut | Beklenen | Gerçekleşen |
|---|---|---|---|
| 3–4 | `uret`, iki kez + `--tohum 7` | 12 dosya; aynı tohum aynı, farklı tohum farklı | ✅ 12 dosya; `cmp` aynı / farklı |
| 5 | `file cikti/optik.txt` | Windows-1254, CRLF; 1. satır `0000000001CEVAP ANAHTARI       A…` | ✅ "ISO-8859 text, with CRLF"; satır beklendiği gibi |
| 6 | `oku optik cikti/optik.txt` | Windows-1254 · 109 kayıt · 25 soru · 2 boş numara; 2. ve 85. satır BOS-01/02; anahtar = `cevap-anahtari.txt` A; küçük harfler büyük | ✅ aynen; `0 hata, 1 uyarı` ("2 adet numarası boş kayıt…"), çıkış 0 |
| 7 | `oku optik cikti/optik-utf8.txt` | UTF-8, kayıtlar 6 ile aynı | ✅ `diff` farksız |
| 8 | kısa satır eklenmiş kopya | `Satır 110: Satır çok kısa…`, 109 kayıt, çıkış 1 | ✅ |
| 9 | `oku sinif` × 4 dosya (`.xlsx`, şube 1, şube 2, **`.xls`**) | 110 / 55 / 55 / 110; başlık 5; `003301090` korunur; 0 hata | ✅ dördü de |
| 10a | geçersiz numara + boş satır | satır 6 geçersiz numara hatası, boş satır sessiz, 108 öğrenci | ✅ |
| 10b | başlığın üstüne 12 satır | "Başlık satırı bulunamadı…", çıkış 1 | ✅ |
| 3. karar | aynı no+ad (farklı harf büyüklüğü) ve aynı no+farklı ad | satır 116 uyarı "tek kayıt sayıldı"; satır 117 hata "7. ve 117. satırlarda farklı adlarla", 109 öğrenci | ✅ |
| 11 | `oku puan cikti/acik-uclu-puanlar.xlsx` | 10 soru, 110 satır, 2 girmedi; satır 46 (233301043) toplam uyarısı, 55,5 kullanılır | ✅ |
| 12a | `oku puan …/acik-uclu-yalniz-puan.xlsx` | değer sütunu 3, 2 girmedi | ✅ |
| 12b | `oku eknot cikti/proje-notlari.xlsx` | 109 satır, son satır `249999999` | ✅ |
| 12c | `oku gano cikti/gano.xlsx` | 110 satır, 0–4 arası | ✅ (1,80–3,89) |
| 12d | GANO 4,5 yapılmış kopya | `Satır 2: … (4,5) 0–4 aralığında olmalıdır`, çıkış 1 | ✅ |
| 13a | `oku puan cikti/sinif-listesi.xlsx` | "Değer sütunu bulunamadı", sütun listesi | ✅ |
| 13b | aynısı `--sutun 1` | değer sütunu 1; satır 117 altbilgisi "Öğrenci numarası boş" | ✅ |
| 14 | `oku sinif cikti/optik.txt` | "Dosya okunamadı… .xlsx veya .xls…", istisna yok, çıkış 1 | ✅ |

## Kendiniz denemek için
```bash
cd backend && dotnet build && dotnet test          # Docker açık olmalı
cd ../tools/ornek-veri && dotnet run -- uret        # cikti/OZET.md özel durumları listeler
dotnet run -- oku optik cikti/optik.txt
dotnet run -- oku sinif cikti/sinif-listesi-eski.xls
dotnet run -- oku puan  cikti/acik-uclu-puanlar.xlsx
dotnet run -- oku eknot cikti/proje-notlari.xlsx
dotnet run -- oku gano  cikti/gano.xlsx
dotnet run -- oku puan  cikti/sinif-listesi.xlsx --sutun 1
```
Tekrar kuralını Excel'de denemek için `sinif-listesi.xlsx`'in sonuna bir öğrencinin satırını bir kez aynı adla, bir kez farklı adla ekleyip `oku sinif` çalıştırın.
