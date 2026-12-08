# Gerçek veri uyarlaması özeti (`gercek-veri-uyarlama`)

Hocanın verdiği gerçek dosyalara (`gercek-veri/ornek_optik_cikti.txt`, `gercek-veri/Sinif_Listesi.xlsx`) uyarlama.
`gercek-veri/` `.gitignore`'da; repoya hiçbir gerçek ad/numara girmedi (testlerde satır numarası ve sayılar kullanılıyor).
Branch **PR #8 ile main'e merge edildi** (`1371969`), CI yeşil. (Aşama 6 özeti git geçmişinde: `git show 19333aa:docs/ozet.md`.)

## Doğrulanan bulgular
| Bulgu | Sonuç |
|---|---|
| Optik: UTF-8 (BOM yok), CRLF, son satırda satır sonu yok | ✅ doğrulandı |
| Konumlar: no 0–8, sınav türü 18, kitapçık 20, ad 21–41, cevaplar 42–66 (25 soru) | ✅ doğrulandı |
| Satırlar ~142 karakter, sonu boşluk (cevap alanı 42–141 = 100 soruluk yer) | ✅ doğrulandı (son satır 67 karakter, kırpık) |
| `000000000` satırları = A ve B anahtarı (ad ve sınav türü boş) | ✅ 1. ve 2. satır |
| Numara alanında boşluk (bir hanesi okunamamış numara) | ✅ 11. satır |
| Sınıf listesi: 1. satırda OGRENCINO, ADSOYAD, SINAVNOTU (boş); numaralar Genel biçimli sayı hücresi | ✅ doğrulandı; okuyucu bu başlıkları zaten tanıyordu, sayı → 9 haneli metin dönüşümü de doğruydu (testle bağlandı) |

## Yapılanlar
- **Varsayılan optik ayarı** gerçek konumlara çekildi: cevap alanı **satır sonuna kadar** (bitiş yok). 42–66 sabit yazılmadı, çünkü formda 100 soruluk yer var
  ve 25 sabit olursa farklı soru sayılı sınavlarda yanlış öneri çıkar. Satır sonu boşlukları kırpılır. Soru sayısı önerisi anahtar satırları varsa yalnız onlardan
  (fazladan işaretleyen öğrenci soru sayısını büyütmesin), yoksa tüm satırlardan gelir.
  Veritabanında hâlâ **eski varsayılan** duruyorsa API açılışında yenisiyle değiştirilir; yönetici değiştirmişse dokunulmaz. Sınavların snapshot'ı değişmez.
- **Anahtar satırları** (`OgrenciNoKurali.AnahtarNumarasiMi`: tamamı sıfır): hiçbir zaman öğrenci sayılmaz (seçilmeseler bile). Boş ad ve tekrar eden numara için uyarı verilmez.
  2. adımda her kitapçık, kitapçık alanı o harf olan anahtar satırıyla **ön seçili** gelir (cevaplar dolu, "Optikten seç" sekmesi açık). Hoca değiştirebilir.
  "Optikten seç" listesinde bu satırlar "Cevap anahtarı" etiketiyle gösterilir. 1. adım özeti "15 öğrenci + 2 cevap anahtarı satırı" biçiminde.
- **Okunamayan hane**: satır hatalı sayılmaz, uyarı verilir. Yeni öneri türü `OkunamayanHane`: okunamayan haneler joker sayılır, aynı uzunlukta ve okunan haneleri
  aynı **tek** numara önerilir (iki yönde de tek olmalı). Sıra: benzer numara → okunamayan hane → ad benzerliği. Arayüzde okunamayan hane `?` olarak gösterilir ve vurgulanır.
- **Örnek veri üretici** gerçek biçimde üretiyor: `optik.txt` UTF-8/CRLF/142 karakter/son satır kırpık, en üstte A ve B anahtar satırları, okunamayan haneli 1 numara.
  `sinif-listesi.xlsx` gerçek biçimde (OGRENCINO/ADSOYAD/SINAVNOTU, sayı hücresi). Eski OBİS benzeri liste `sinif-listesi-obis.xlsx`, Windows-1254 kopya `optik-1254.txt` oldu.
- **Demo**: `demo-veri-hazirla.sh` örnek veriyi her seferinde yeniden üretiyor, B anahtarı da optikten (2. satır). Uçtan uca çalıştı: 108 eşleşme, 5/5 adım, analiz hazır.
- **Test verisi** `backend/tests/TestVerisi/`: gerçek dosyaların biçiminde, sahte adlı `optik-gercek-bicim.txt` (2 anahtar + 6 öğrenci) ve
  `sinif-listesi-gercek-bicim.xlsx` (7 öğrenci; gerçek xlsx'in iskeleti, veriler sahte, yazar bilgisi "SDS").
- GEREKSINIMLER §7.1 ve §7.3 güncellendi. Örnek satır artık gerçek düzende: `233301014         1 AAHMET YILMAZ         AAEEEABCDD...`.
  "Anahtar satırı otomatik tanınmaz" kararının yerine yeni karar yazıldı.

## Testler
| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| Birim testleri | ✅ 511/511 (2. turda 504 → 511; yeni: anahtar numarası, okunamayan hane, joker öneri, parser, gerçek biçimli küçük dosyalar, Sinav kuralları) |
| Entegrasyon testleri | ✅ 46/46 (yeni: sahte gerçek biçimli dosyalarla uçtan uca, **gerçek dosyalarla uçtan uca**, eski ayarın güncellenmesi) |
| Gerçek dosya testi `gercek-veri/` yokken | ✅ atlanıyor (CI'de çalışmaz) |
| `npm run lint` / `npm test` / `npm run build` | ✅ temiz / 60/60 / ✅ |
| `./demo-veri-hazirla.sh` | ✅ (betik artık silmeden önce `../sds-yedekler/` altına yedek alıyor; denendi) |

**Gerçek dosyalarla uçtan uca sonuç** (beklenenle birebir): optikte 15 öğrenci, listede 17; 13 otomatik eşleşme; 2 öneri (14. satır benzer numara,
11. satır okunamayan hane); 2 girmedi; soru başı 4 puanla 5. satır 84, 17. satır 80, 11. satır 36, 13. satır 0; öneriler onaylanınca 15 kişinin ortalaması 30,13.

## Elle deneme
Sunucular arka planda açık: http://localhost:5173, API http://localhost:5080. Giriş: `hoca@selcuk.edu.tr` / `hoca10003*`.
1. **MAT102 Ayrık Matematik** → Vize → Çoktan seçmeli. Optik olarak `gercek-veri/ornek_optik_cikti.txt`, sınıf listesi olarak `gercek-veri/Sinif_Listesi.xlsx` yükleyin.
   Beklenen: "15 öğrenci + 2 cevap anahtarı satırı · 25 soruluk cevap alanı · UTF-8". 11. satır için okunamayan hane uyarısı çıkar, hata çıkmaz.
2. Adım 2: Kitapçık sayısı 2. A ve B panelleri "Optikten: 1./2. satır (cevap anahtarı satırı)" ile dolu gelir, puanlar 4. Başka satır seçmeyi ya da elle değiştirmeyi deneyin.
3. Adım 3: 13 eşleşme, 2 öneri ("Benzer numara" ve "Okunamayan hane"; okunamayan hane `?` ile vurgulu), listede 2 girmedi. Önerileri onaylayın.
4. Adım 4: puanları ve özet ortalamayı (30,13) kontrol edin.
5. BIL301'de demo verisi hazır (Vize tamamlanmış, analiz raporu açılabilir).

## Bilinen eksikler / notlar
- ~~Numara alanının sonundaki okunamayan hane kırpılıyordu~~ → düzeltildi (2. tur): numara her zaman 9 hane, alan kırpılmaz; baştaki/sondaki boşluk da
  joker sayılır (örn. `24331204 ` ↔ `243312045`). Alan tamamen boşsa yine `BOS-xx`.
- Anahtar satırı kuralı "numaranın tamamı sıfır". Gerekirse yönetici ayarına taşınabilir (Aşama 10).
- Sınav türü kodları (`1` = Vize) hâlâ `[AÇIK]`: gerçek dosyada yalnız `1` görüldü.
