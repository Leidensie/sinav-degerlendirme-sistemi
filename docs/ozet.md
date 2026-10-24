# Aşama 6 özeti – Öğrenme çıktıları + Sınav Başarı Analiz Raporu

Branch: `asama-6-ogrenme-ciktilari-analiz` → **PR #7 ile main'e merge edildi** (`da9ced2`).

## Teslim durumu
| Adım | Sonuç |
|---|---|
| 2. tur değişikliği (mevcut çıktı önerisi kaldırıldı) | ✅ commit `c6ffd7d` |
| Tüm testler (yerel) | ✅ birim 470/470, entegrasyon 43/43, Vitest 59/59; Release build 0 uyarı; lint temiz; frontend build ✅ |
| Push | ✅ `origin/asama-6-ogrenme-ciktilari-analiz` |
| PR | ✅ [#7](https://github.com/Leidensie/sinav-degerlendirme-sistemi/pull/7) |
| CI (Backend build + test, Frontend lint + test + build) | ✅ yeşil |
| Merge | ✅ main'e merge edildi; yerelde `main`e geçildi |
| Arka plandaki sunucular | ✅ durduruldu (API 5080 ve Vite 5173 kapalı; Docker `db` çalışıyor) |
| Aşama 7 | ⏸ başlatılmadı (sizin başlatmanızı bekliyor) |

## 2. tur: mevcut çıktı önerisi kaldırıldı
- Yeni çıktı yazınca dersin katalogundaki aynı/benzer çıktıyı önerme kaldırıldı (arayüzdeki öneri kutusu, sunucudaki `CiktiMetni.KarsilastirmaAnahtari`).
- Yapay zeka için yer: `Sds.Application/YapayZeka/IYapayZekaServisi` › `BenzerCiktilariOnerAsync(metin, katalog)`; şimdilik `BosYapayZekaServisi`
  (boş liste, DI'da kayıtlı). Arayüzde `OgrenmeCiktilariAdimi` › `yeniEkle` içinde işaretli yer. ILERLEME'de "yapay zeka gelince eklenecek" maddesi var.
- Değişmeyenler: Getir, Önceki Sınavdan Kopyala, çıktı kimliği kuralı, aynı sınavın listesinde aynı metin engeli.

## Kontrol sonuçları (yerel, 1. tur)

| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| `dotnet test` (birim) | ✅ 471/471 (önceki 426 + 45 yeni) |
| `dotnet test` (entegrasyon, Testcontainers) | ✅ 43/43 (önceki 37 + 6 yeni) |
| `npm run lint` | ✅ temiz |
| `npm test` (Vitest) | ✅ 60/60 (önceki 45 + 15 yeni) |
| `npm run build` | ✅ (ana paket 431 kB değişmedi; analiz sayfası ayrı parça, 400 kB / gzip 113 kB, yalnız analiz açılınca yüklenir) |
| Playwright uçtan uca (ayrı `sds_e2e` veritabanı, sonra silindi) | ✅ Notları Kaydet → 5. adım; eşleme kilidi; seçilen numaranın diğer hücrede pasif olması; toplu giriş; listede aynı metin engeli; matriste sürükleyerek ekleme ve çıkarma; klavyeyle işaretleme; sorusuz çıktı uyarısı; onaylı silme; taslak kaydedip yenileyince matrisin korunması; Kaydet ve Analizi Gör; **raporda ÖÇ değerleri API ile birebir**; kitapçık süzgeci; B kitapçıklı öğrencinin incelemesi; yazdırma görünümü; Excel İndir; ders kartından Analiz; salt okunur sihirbaz; Düzenlemeye Aç (analiz kapanır); finalde Getir, Önceki Sınavdan Kopyala (aynı kimlikler); tek kitapçıkta eşleme paneli yok; mobilde yatay taşma yok; konsol hatası yok |

## Commit'ler
1. `feat(ogrenme-ciktilari)`: çıktı başarısı, kitapçık eşlemesi ve sınav analizi Domain kuralları (+ elle hesaplanmış örnekle birim testleri)
2. `feat(ogrenme-ciktilari)`: 5. adım API'si, çıktı kataloğu, analiz ucu ve Excel'i, migration (+ entegrasyon testleri)
3. `feat(ogrenme-ciktilari)`: 5. adım arayüzü ve analiz raporu sayfası
4. `docs`: ILERLEME, GEREKSINIMLER kararları, bu özet

## Elle hesaplanmış örnek (kabul ölçütü 8), testten önce doğrulandı
A anahtarı `ABCDE`, puanlar 10, 20, 20, 25, 25. B→A: B1→A3, B2→A1, B3→A5, B4→A2, B5→A4 (B anahtarı `CAEBD`, puanlar 20, 10, 25, 20, 25).
ÖÇ1 = {A1, A2, A3} (50 p), ÖÇ2 = {A3, A4, A5} (70 p).

| Öğrenci | Kit. | Cevap | ÖÇ1 | ÖÇ2 | Ham |
|---|---|---|---|---|---|
| Ö1 | A | `ABC--` | 50/50 = %100 | 20/70 = %28,571 | 50 |
| Ö2 | B | `CBEB-` (B2 yanlış) | 40/50 = %80 | 45/70 = %64,286 | 65 |
| Ö3 | A | `---DE` | %0 | 50/70 = %71,429 | 50 |
| **Sınıf** | | | **%60 · ulaşan %66,67** | **%54,762 · ulaşan %66,67** | |

Test (`CiktiBasarisiElleHesapTestleri`) tüm sistem üzerinden (optik → anahtar → eşleştirme → 5. adım → analiz) birebir bu değerleri verir. Ek olarak:
Ö2'nin cevapları A numarasına doğru çevrilir; soru doğru sayıları 1, 2, 2, 1, 2; girmeyen ve optik cevabı olmayan öğrenci çıktı analizini değiştirmez;
analiz sınava kopyalanmış eşikleri kullanır. Örnek veriyle (110 öğrenci, 25 soru, A/B) entegrasyon testi de beklenenleri sistemden bağımsız hesaplayıp karşılaştırır.

## Yapılanlar (kısa)
- **Kitapçık soru eşleştirmesi**: B (C, D) kitapçığının her sorusu için A karşılığı. Seçilen numara aynı kitapçıkta tekrar seçilemez, toplu giriş ("6, 25, 22, ..."),
  "Tüm hücreleri doldurun" uyarısı, sıfırla. Kaydedilmeden çıktı girişi açılmaz. Eşlenen sorularda puan farkı varsa uyarı. Tek kitapçıkta panel yok.
- **Öğrenme çıktıları**: ekle, metni düzenle, sırala, onaylı sil. **Getir**: dersin (aynı kod, her yıl) önceki çıktıları, kullanıldığı sınavlarla.
  **Önceki sınavdan kopyala**: soru sayısı tutan sınavın çıktıları ve matrisi. Listede aynı metin engellenir. Mevcut çıktı önerisi yok (2. turda kaldırıldı, yapay zeka gelince).
- **Matris**: A numarasına göre sütunlar, başlık satırı ve çıktı sütunu sabit, yatay kaydırma; sürükleyerek aralık seçme (boş hücreden başlarsa ekler,
  doludan başlarsa çıkarır), "Tüm sorular", "Satırı temizle", klavyeyle işaretleme; sütun altında bağlı değilse ⚠; satır sonunda soru sayısı · toplam puan.
  Uyarılar ("3 soru hiçbir çıktıya bağlı değil", "ÖÇ4'e hiç soru bağlanmadı") kaydı engellemez. Değişiklikler "Taslağı Kaydet" ya da "Kaydet ve Analizi Gör" ile yazılır.
- **Çıktı kimliği** (sizin düzeltmeniz B): kalıcı ve metinden bağımsız; sınav metnin snapshot'ını tutar; vize raporu finalde yapılan metin düzeltmesinden etkilenmez;
  dönem birleştirmesi kimlikle yapılacak.
- **Tamamlama**: "Kaydet ve Analizi Gör" → sınav Tamamlandı, eşikler (geçme 60, çıktı %50) sınava kopyalanır, analiz açılır. Tamamlanmış sınav salt okunur; "Düzenlemeye Aç".
- **Analiz raporu**: kartlar (Toplam/Giren, Ortalama, Başarı Oranı, Medyan, Std. Sapma, Min/Maks), genel bilgiler, puan dağılımı, **Öğrenme Çıktıları Başarısı**
  ("ÖÇ2: ortalama %57,8 · ulaşan öğrenci %65,7"; soru bağlı değilse "hesaplanamadı"), soru halkaları (kırmızı < %50 ≤ sarı < %70 ≤ yeşil, oran yazılı),
  şık dağılımı (kitapçık süzgeci, doğru şık ✓), öğrenci incelemesi (A no + kitapçıktaki no, verdiği / doğru cevap, puan, çıktı başarıları), Yazdır, Excel İndir.

## Elle test listesi
Hazırlık: `docker compose up -d db`, API ve `npm run dev`; `hoca@selcuk.edu.tr` / `hoca10003*`. Örnek dosyalar `tools/ornek-veri/cikti/`;
B→A eşlemesi `cevap-anahtari.txt`'nin altında.

1. Yeni ders → Vize (çoktan seçmeli) → 1–4. adımları örnek dosyalarla tamamlayın (A/B, anahtar `cevap-anahtari.txt`'den). "Notları Kaydet" sizi **5. adıma** götürmeli.
2. Kitapçık eşleştirmesi kaydedilmeden "Kitapçık soru eşleştirmesini kaydetmeden öğrenme çıktısı girişi açılmaz" uyarısı görünmeli.
3. B1'de A6'yı seçin: B2'nin listesinde A6 pasif olmalı. Bir hücreyi boş bırakınca "Tüm hücreleri doldurun" çıkmalı, kaydet pasif olmalı.
4. "Toplu gir"e `cevap-anahtari.txt`'deki A numaralarını virgülle yapıştırın → Uygula → Eşleştirmeyi Kaydet. Panel "kaydedildi" satırına kapanmalı; Düzenle ile açılmalı.
5. İki çıktı ekleyin. Aynı metni küçük harf/noktalamayla yeniden yazınca "Bu çıktı listede zaten var (ÖÇ1)" demeli.
6. Matriste ÖÇ1 satırında 1. hücreden 10. hücreye sürükleyin: 1–10 işaretlenmeli. ÖÇ2'de "Tüm sorular", sonra 1–7 arasında sürükleyin: kaldırılmalı.
   Sütun altında bağlanmamış soru varsa ⚠, satır sonunda soru sayısı · puan (her soru 4 puan) doğru olmalı. Tab ile bir hücreye gelip Boşluk: işaretlenmeli.
7. Soru bağlamadığınız üçüncü bir çıktı ekleyin: "ÖÇ3'e hiç soru bağlanmadı" uyarısı. Sonra onu Sil (onay penceresi).
8. Metni "Düzenle" ile değiştirin, ↑/↓ ile sırasını değiştirin. "Taslağı Kaydet" → sayfayı yenileyin: her şey korunmuş olmalı.
9. "Kaydet ve Analizi Gör" → analiz raporu açılmalı. Kartları 4. adımdaki özetle karşılaştırın (aynı olmalı). Başarı oranı = 60 ve üstü / giren.
10. "Öğrenme Çıktıları Başarısı": bir çıktının sorularını ve ortalamasını, Excel İndir → "Öğrenme Çıktıları" sayfasındaki öğrenci başarılarıyla karşılaştırın
    (ortalama = sütun ortalaması, ulaşan = ≥ 50 olanların sayısı).
11. Soru halkaları renk eşiklerine uymalı; bir halkanın üstüne gelince "x/y doğru · puan · ÖÇ" ipucu.
12. Şık dağılımında "B kitapçığı"na geçin: doğru şıklar B anahtarına göre değişmeli.
13. Öğrenci incelemesinde B kitapçıklı bir öğrenci seçin: "Kitapçıktaki no" sütunu ve A'ya çevrilmiş sıralama; doğru sayısı ham puan / 4 olmalı.
14. Yazdır (önizleme): üst çubuk ve düğmeler gizli, kartlar bölünmeden sayfalanmalı.
15. Ders sayfası: Vize kartı "sınav girişi tamamlandı" ve "Analizi Gör"; menüde Analiz açık.
16. Sınavı Düzenle: "Sınav girişi tamamlandı" bandı; adımlar gezilebilir ama düğmeler pasif. "Düzenlemeye Aç" → taslak; analiz adresi hata vermeli.
    5. adımda yeniden "Kaydet ve Analizi Gör" → rapor geri gelmeli.
17. Final sınavı açın (1–4. adımlar), 5. adımda vizedeki bir çıktının metnini farklı yazımla yazın ("Temel Veri Yapilarini Aciklar"): **öneri çıkmamalı**,
    doğrudan yeni çıktı olarak eklenmeli. Aynı sınavın listesinde zaten olan metni yeniden eklemek ise engellenmeli.
    "Öğrenme Çıktılarını Getir" vizenin çıktılarını "2026-2027 Güz · Vize" etiketiyle listelemeli. "Önceki Sınavdan Kopyala" vizeyi göstermeli (soru sayısı farklıysa pasif).
18. Finalde getirilen bir çıktının metnini düzeltip tamamlayın; **vize raporunda eski metin**, final raporunda yeni metin görünmeli.
19. Tek kitapçıklı sınavda kitapçık eşleştirme paneli hiç görünmemeli.
20. Telefon genişliğinde (390 px) analiz ve 5. adım yatay taşmamalı; matris kendi içinde kaymalı.
21. Başka bir hocayla girip aynı dersin analiz adresini açın: yetki hatası.

## Varsayımlar (✅ onaylandı)
1. Soru bağlanmamış çıktı **sınavın tamamlanmasını engellemez** (uyarı verir); raporda "hesaplanamadı" görünür.
2. Analiz eşikleri (geçme 60, çıktı %50) şimdilik ayrı bir ayar (`AnalizKurallari`); Aşama 10'da notlandırma yönetmeliğindeki geçme eşiğiyle birleştirilecek.
3. Kaydedilip sonra sınavdan çıkarılan çıktı katalogda kalır ama hiçbir sınavda kullanılmıyorsa "Getir"de gösterilmez.
4. "Önceki sınavdan kopyala" çıktıları katalogdaki **en son metinle** getirir (kaynak sınavın snapshot'ıyla değil).
