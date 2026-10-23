# Aşama 2 özeti – Örnek veri üretici + dosya okuyucular

Branch: `asama-2-dosya-okuyucular` (main'e **merge edilmedi**, push edilmedi; onay bekliyor).

## Sonuçlar

| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| `dotnet test` (birim) | ✅ 160/160 (önceki 50 + 110 yeni) |
| `dotnet test` (entegrasyon, Testcontainers) | ✅ 11/11 |
| `npm run lint` | ✅ temiz |
| `npm test` | ✅ 4/4 |
| `npm run build` | ✅ |

## Yapılanlar
- **Optik parser** (`IOptikParser` → `OptikParser`): alan konumları yalnızca `OptikFormatAyari`'ndan okunuyor (ayar doğrulaması: çakışma, ters aralık).
  Kodlama algılama: UTF-8 (BOM'lu/BOM'suz), UTF-16 BOM, Windows-1254. Numarası boş kayıtlara `BOS-01`, `BOS-02` … veriliyor ve bildiriliyor.
  Cevaplar A–E dışındakiler `-`, küçük harf büyüğe. Soru sayısı en uzun cevaptan öneriliyor. Hatalar ve uyarılar satır numarasıyla dönüyor.
- **Sınıf listesi okuyucu** (`ISinifListesiOkuyucu`): başlık ilk 15 satırda (tüm sayfalarda) aranıyor, "Öğrenci No" "No"dan önce geliyor, ad + soyad birleştiriliyor,
  baştaki sıfırlar korunuyor (metin ve `000000000` biçimli sayı hücresi), boş satırlar atlanıyor.
- **Puan listesi okuyucu** (`IPuanListesiOkuyucu`): açık uçlu puan (PUAN/NOT/SINAVNOTU + S1..Sn + Toplam), ek not şablonu (OGRENCINO, ADSOYAD, SINAVNOTU) ve GANO.
  Değer sütunu bulunamazsa sütun listesi dönüyor, seçilen sütunla tekrar okunabiliyor. Soru toplamı ≠ dosyadaki toplam → uyarı.
- **`tools/ornek-veri`**: tohumlu sahte veri üretici (110 öğrenci, 2 şube, A/B 25 soru, 2 boş numara, 1 anahtar satırı, 1 hatalı numara, 2 girmeyen,
  proje notu, S1..S10 açık uçlu, GANO) ve okuyucuları komut satırından deneyen `oku` komutu. Çıktıdaki `OZET.md` özel durumların satır numaralarını listeliyor.
- Ayrıntılar: `docs/ILERLEME.md` › Aşama 2.

## Bilinen eksikler
- Optik format ayarı henüz veritabanında (`SistemAyari`) değil; okuyucular ayarı parametre alıyor. Kayıt + yükleme ucu Aşama 4, yönetim sayfası Aşama 10.
- API ucu ve arayüz yok; elle deneme şimdilik komut satırından.
- GEREKSINIMLER §7.1'deki örnek satır varsayılan ayarla uyuşmuyor (örnekte ad 9. karakterde başlıyor, kitapçıktan sonra boşluk var). Varsayılan ayar esas alındı.
  **Gerçek bir optik dosya gelince ayarın kontrol edilmesi gerekiyor.**
- `[AÇIK]` OBİS başlık adları varsayım (`BaslikEslemeAyari.Varsayilan`). Eski `.xls` desteklenmiyor (anlaşılır hata veriliyor).
- Girmedi işaretleri (`G`, `GR`, `GM`, `Girmedi`, `-`) ve tekrarlanan numaranın hata sayılması varsayım.

## Elle test listesi

Önkoşul: Docker çalışıyor (entegrasyon testleri için), repo kökündesiniz.

1. **Branch'e geç ve derle**
   `git checkout asama-2-dosya-okuyucular && cd backend && dotnet build` → 0 uyarı, 0 hata.
2. **Testleri çalıştır**
   `dotnet test` → birim 160, entegrasyon 11 test geçmeli.
3. **Örnek veriyi üret**
   `cd ../tools/ornek-veri && dotnet run -- uret` → `cikti/` altında 11 dosya listelenir.
   `cikti/OZET.md`'yi açın; aşağıdaki adımlarda satır numaraları buradan kontrol edilecek.
4. **Aynı tohum = aynı veri**
   `dotnet run -- uret --cikti /tmp/v2; cmp cikti/optik.txt /tmp/v2/optik.txt` → çıktı yok (dosyalar aynı).
   `--tohum 7` ile üretilen dosya farklı olmalı.
5. **Optik dosyasına göz at**
   `file cikti/optik.txt` → "ISO-8859 text, with CRLF line terminators" (Windows-1254). Bir metin düzenleyicide 1. satır `0000000001CEVAP ANAHTARI       A…` olmalı (no 0–8, sınav türü `1`, ad, kitapçık `A`, cevaplar).
6. **Optik okuma (Windows-1254)**
   `dotnet run -- oku optik cikti/optik.txt`
   - İlk satır: `Kodlama: Windows-1254 · Kayıt: 109 · Soru sayısı: 25 · Numarası boş: 2`
   - Türkçe adlar (Ş, Ğ, İ, Ö, Ü, Ç) bozulmadan görünmeli.
   - OZET.md'deki boş numaralı satırlarda `BOS-01`, `BOS-02` görünmeli.
   - En altta: `UYARI  2 adet numarası boş kayıt tespit edildi ve otomatik olarak tanımlandı.` ve `0 hata`.
   - 1. satırın cevapları `cikti/cevap-anahtari.txt`'deki `A:` satırıyla aynı olmalı.
   - OZET.md'deki "küçük harf" satırlarında cevaplar yine büyük harf; `*` ve boşluklar `-` olmalı.
7. **Optik okuma (UTF-8)**
   `dotnet run -- oku optik cikti/optik-utf8.txt` → `Kodlama: UTF-8`, kayıtlar 6. adımla aynı.
8. **Hatalı optik satırı**
   `cp cikti/optik.txt /tmp/bozuk.txt; printf '233301999KISA\r\n' >> /tmp/bozuk.txt; dotnet run -- oku optik /tmp/bozuk.txt`
   → `HATA   Satır 110: Satır çok kısa …`, diğer 109 kayıt yine okunur, çıkış kodu 1 (`echo $status` / bash'te `echo $?`).
9. **Sınıf listeleri**
   - `dotnet run -- oku sinif cikti/sinif-listesi.xlsx` → `Başlık satırı: 5 · Öğrenci: 110`, `003301090` gibi baştaki sıfırlı numaralar korunmuş, `0 hata, 0 uyarı`.
   - `… cikti/sinif-listesi-sube-1.xlsx` ve `… sube-2.xlsx` → 55'er öğrenci. Şube 2'de numaralar sayı hücresi ve "No" sıra numarası olduğu hâlde öğrenci numaraları doğru gelmeli.
   - Dosyaları LibreOffice/Excel'de açıp görünümü kontrol edin (OBİS benzeri başlık bloğu, altta "Toplam öğrenci sayısı" satırı okunmamış olmalı).
10. **Kendi düzenlediğiniz liste**
    `sinif-listesi.xlsx`'i açın, bir öğrencinin numarasını `23330A001` yapın, bir satırı tamamen silin (boş bırakın), başlığın üstüne 12 satır daha ekleyip kaydedin.
    `oku sinif` → geçersiz numara satır numarasıyla HATA; boş satır sessizce atlanır; başlık 15. satırı geçtiyse "Başlık satırı bulunamadı" hatası.
11. **Açık uçlu puanlar**
    `dotnet run -- oku puan cikti/acik-uclu-puanlar.xlsx` → `Soru sayısı: 10 · Satır: 110`, 2 öğrenci `girmedi`,
    OZET.md'deki "Toplam sütunu yanlış" öğrencisi için `UYARI … uyuşmuyor; soru puanlarının toplamı kullanıldı`.
12. **Yalnız puan, ek not, GANO**
    - `oku puan cikti/acik-uclu-yalniz-puan.xlsx` → değer sütunu 3, "G" yazanlar `girmedi`.
    - `oku eknot cikti/proje-notlari.xlsx` → 109 satır; son satır `249999999` (sınıf listesinde yok; eşleşmeyen satır raporu Aşama 5'te).
    - `oku gano cikti/gano.xlsx` → 110 satır, değerler 1,60–3,90. Excel'de bir değeri `4,5` yapın → aralık HATA'sı.
13. **Değer sütunu seçimi**
    `dotnet run -- oku puan cikti/sinif-listesi.xlsx` → `UYARI Değer sütunu bulunamadı …` ve `Sütunlar: 1=Sıra No, …`.
    `… --sutun 1` ile tekrar → `Değer sütunu: 1`, sıra numaraları değer olarak okunur (seçimin çalıştığını gösterir). 117. satırdaki "Toplam öğrenci sayısı" altbilgisi seçilen sütunda olduğu için `Öğrenci numarası boş` hatası beklenir.
14. **Excel olmayan dosya**
    `dotnet run -- oku sinif cikti/optik.txt` → `HATA Dosya okunamadı. Lütfen .xlsx biçiminde …`, istisna yığını basılmamalı.
15. **CI**: branch push edildiğinde (onayınızla) GitHub Actions'ta backend ve frontend işleri yeşil olmalı (üretici projesi çözüme ekli, o da derlenir).
