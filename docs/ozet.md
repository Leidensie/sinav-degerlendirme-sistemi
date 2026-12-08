# Aşama 7 özeti – Açık uçlu sınav sihirbazı ve analizi

Branch: `asama-7-acik-uclu` → push edildi, **merge edilmedi**. (Önceki özet git geçmişinde: `git show e1c09f6:docs/ozet.md`.)

## Kontrol sonuçları (yerel)
| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| `dotnet test` (birim) | ✅ 533/533 (önceki 511 + 22 yeni) |
| `dotnet test` (entegrasyon, Testcontainers) | ✅ 51/51 (önceki 46 + 5 yeni; gerçek sınıf listesiyle olan dahil, dosya yoksa atlanır) |
| `npm run lint` | ✅ temiz |
| `npm test` (Vitest) | ✅ 63/63 (önceki 60 + 3 yeni) |
| `npm run build` | ✅ |
| `./demo-veri-hazirla.sh` | ✅ BIL301 Vize (çoktan seçmeli) + Final (açık uçlu) tamamlandı; öncesinde veritabanı `../sds-yedekler/` altına yedeklendi |
| Arayüz (headless tarayıcı) | ✅ 5 adım ve analiz sayfası konsol hatasız; gerçek listeyle geçici bir sınavda yükleme → soru sayısı → elle puan → şablon indirme denendi, sınav sonra silindi |

## Kurallar (verdiğiniz kararlar)
1. SINAVNOTU (ya da S sütunlarının hepsi) boş → **Girmedi** (−1). 0 → girdi, 0 aldı. "G", "GR", "GİRMEDİ", "-" de girmedi. Testli.
2. S1..Sn varsa ham puan = soru toplamı (boş soru 0). SINAVNOTU toplamla uyuşmazsa satır numarasıyla uyarı verilir.
   Soru puanı tam puanı ya da toplam maksimum puanı aşarsa satır numarasıyla hata verilir ve adım tamamlanmaz. 7,5 kabul edilir, ham puan `PuanYuvarlama` ile yuvarlanır.
3. Yalnız SINAVNOTU varsa ham puan = SINAVNOTU. Çıktı analizinde "Soru bazlı puan olmadığı için hesaplanamadı" yazar, %0 gösterilmez (ekranda ve Excel'de).
4. SINAVNOTU boşsa 3. adımda üç yol var: doldurulmuş şablon (sınıf listesiyle dolu: `OGRENCINO, ADSOYAD, S1..Sn, SINAVNOTU`), ayrı bir puan dosyası, tabloda elle.
5. Puan dosyasında olup sınıf listesinde olmayan numara alınmaz; uyarı verilir ve satır numarasıyla listelenir.
6. Kitapçık eşleştirmesi açık uçluda görünmez; analizde şık dağılımı yok.
7. Harf notu sütunu ve harf notu dağılımı harf şemasına bağlı olduğu için **Aşama 8'e** bırakıldı; ILERLEME'ye not edildi, analizde yer tutucu var.

**Kendi verdiğim karar:** Soru tam puanları varsayılan olarak eşit dağıtılıyor (maks / n), istenirse her soru için elle giriliyor (toplam maksimum puana eşit olmalı).
Dinamik dağıtımda 33,333… gibi tam puanlarda hocanın 33,34 yazması kabul ediliyor (tam puanın 2 haneye yukarı yuvarlanmışı).

## Yapılanlar (kısa)
- **Sihirbaz**: Sınıf Listesi → Soru Sayısı → Not Yükleme → Not Düzenleme (ortak) → Öğrenme Çıktıları (ortak).
  - Listede puan varsa 1. adımda otomatik alınıyor; soru sayısı S sütunlarından öneriliyor.
  - Puanlar numaraya bağlı tutuluyor: liste ya da soru yapısı değişirse silinmiyor, yalnız adımın onayı düşüyor.
- **Analiz (§9.2)**:
  - Kartlar: Toplam, Ortalama, Başarı Oranı, Soru Sayısı.
  - Öğrenci seçimi: ham/düzeltilmiş puan, soru puanları ve çıktı başarıları.
  - Puan dağılımı, "Öğrenim Çıktıları ve Soru Eşleşmeleri", soru bazlı başarı halkaları.
  - Yazdır, Excel İndir, Derse Geri Dön.
- **Elle hesaplanmış örnek** (birim testinde, belgeli): 5 soru, tam puanlar 10/20/20/30/20, ÖÇ1 = S1–S3, ÖÇ2 = S3–S5. 3 soru bazlı öğrenci, 1 yalnız toplamlı (79,5 → 80), 1 girmedi.
  - ÖÇ1: %50, ulaşan 2/3. ÖÇ2: 95/210 = %45,24, ulaşan 2/3. Ortalama 55, başarı %50. Sistem birebir aynı sonucu veriyor.
- **Ortak bileşen değişikliği**: `CiktiBasarilari` iki sınav türünde ortak (başlık ve "hesaplanamadı" metni parametreli).
- **Örnek veri**: Açık uçlu puan dosyaları gerçek liste biçimine çevrildi.

## Commit'ler
1. `feat(acik-uclu)`: açık uçlu sınav sihirbazı ve analizi (backend: Domain, Application, API, migration, örnek veri, testler)
2. `feat(acik-uclu)`: sihirbaz adımları ve analiz sayfası (frontend)
3. `docs`: Aşama 7 – GEREKSİNİMLER kararları, ILERLEME, KURULUM, demo betiği ve bu özet

## Elle test listesi
Sunucular arka planda açık: http://localhost:5173 (`hoca@selcuk.edu.tr` / `hoca10003*`).
1. **Hazır örnek**: BIL301 → Final → Analiz.
   - Kartlar: 110 öğrenci / 108 giren, ortalama 54,45.
   - ÖÇ1 ve ÖÇ2 başarıları görünür. Öğrenci seçince soru puanları ve çıktı yüzdeleri gelir.
   - Excel İndir'i deneyin.
2. **Gerçek liste, boş SINAVNOTU**: MAT102 → Final → Açık Uçlu.
   - `gercek-veri/Sinif_Listesi.xlsx`'i yükleyin: "Listedeki puan sütunu boş…" uyarısı çıkmalı, 17 öğrenci görünmeli.
   - 2. adımda soru sayısını 5 yapın; "5 soru, maksimum 100 puan olarak tanımlandı" yazmalı.
   - "Puanları eşit dağıt"ı kapatıp toplamı tutmayan tam puanlar girin: hata çıkmalı, ilerlenmemeli.
3. **Şablon**: 3. adımda Şablon İndir.
   - 17 öğrenciyle dolu ve `S1..S5`, `SINAVNOTU` sütunları olmalı.
   - Bazı satırlara soru puanı (7,5 dahil), birine 0, birine "GR" yazıp, bir satırı boş bırakıp yükleyin. Girdi / girmedi sayıları kurallara uymalı.
4. **Hatalar**: Bir soru puanını tam puandan büyük yazıp yükleyin.
   - Satır kırmızı olmalı, "Satır N: S2 puanı (…) sorunun tam puanını (…) aşıyor" yazmalı.
   - "Puanları Kaydet" pasif olmalı. Düzenle ile düzeltince açılmalı.
5. **Listede olmayan numara**: Dosyaya sınıf listesinde olmayan bir numara ekleyip yükleyin. Uyarı çıkmalı, numara listelenmeli, o satır alınmamalı.
6. **Elle giriş**: Bir öğrencide Düzenle → "Yalnız toplam" → 72,5 yazın. Ham puan 73 olmalı. Tüm alanları boşaltınca öğrenci "Girmedi" olmalı.
7. **Yalnız toplam**: Yalnız SINAVNOTU dolu bir dosyayla devam edip çıktı ekleyin ve tamamlayın.
   - Analizde "Soru bazlı puan olmadığı için öğrenme çıktısı başarısı hesaplanamadı" yazmalı, %0 görünmemeli.
   - Excel'de de aynı metin olmalı.
8. **Ortak adımlar**: 4. adımda Proje (%30) ve Bonus kalemi ekleyin; düzeltilmiş puanlar değişmeli. 5. adımda kitapçık eşleştirme paneli görünmemeli.
9. **Çoktan seçmeli bozulmadı**: BIL301 Vize sihirbazı ve analizi eskisi gibi açılmalı.

## Bilinen eksikler
- Harf notu (tablo sütunu, analizdeki öğrenci harf notu ve dağılımı) Aşama 8'de.
- 4. adımda elle değiştirilen ham puan soru puanlarını değiştirmez; çıktı başarısı soru puanlarından hesaplanır (çoktan seçmelideki optikle aynı yaklaşım).
- Kısmen boş soru puanları 0 sayılıyor; ayrıca uyarı verilmiyor.
