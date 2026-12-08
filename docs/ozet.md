# Aşama 8 özeti – Dönem değerlendirme

Branch: `asama-8-donem-degerlendirme` (`asama-7-acik-uclu` üzerinden açıldı) → push edildi, **merge edilmedi**.
⚠ **Aşama 7 henüz main'e merge edilmedi** (PR'ı da açılmadı). Merge sırası: önce Aşama 7, sonra Aşama 8.
(Önceki özet git geçmişinde: `git show 5e15eda:docs/ozet.md`.)

## Kontrol sonuçları (yerel)
| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| `dotnet test` (birim) | ✅ 584/584 (önceki 533 + 51 yeni) |
| `dotnet test` (entegrasyon, Testcontainers) | ✅ 54/54 (önceki 51 + 3 yeni) |
| `npm run lint` | ✅ temiz |
| `npm test` (Vitest) | ✅ 70/70 (önceki 63 + 7 yeni) |
| `npm run build` | ✅ (dönem sayfası ayrı parça, 26 kB) |
| Migration (geliştirme veritabanı) | ✅ öncesinde yedek: `../sds-yedekler/sds-asama8-oncesi-*.dump`; tamamlanmış 2 sınava varsayılan şema yazıldı |
| Arayüz (headless tarayıcı) | ✅ dönem sayfası, süzgeçler, GANO 2,60 → Geçti / 2,40 → Kaldı / silince Şartlı, analizlerde harf dağılımı, not tablosunda harf sütunu; masaüstü + mobil, konsol hatasız |

## Kurallar
1. **Ağırlıklı ortalama** = vize × %40 + etkin sınav × %60. Sonuç tam sayıya yuvarlanır (yarım yukarı), harf notu bu değere göre verilir. Girilmeyen sınav 0 sayılır, listede "–" görünür.
2. **Etkin sınav** = final ile bütünlemeden yüksek olanı. Eşitlerse final sayılır. Final yoksa (Vize + Büt) bütünleme finalin yerine geçer.
3. **Harf notu** varsayılan şemayla verilir: AA 90 · BA 85 · BB 80 · CB 70 · CC 60 · DC 50 · FF 0.
4. **Durum**:
   - Ortalama ≥ 60 ise **Geçti**, altındaysa **Kaldı**.
   - **DC** alan öğrenci GANO yoksa **Şartlı** görünür. GANO ≥ 2,50 girilirse Geçti, altında girilirse Kaldı olur.
   - Başarı oranı = Geçti / Giren. Şartlılar başarılı sayılmaz, ayrı gösterilir.
5. **GANO**:
   - Excel'den (`OGRENCINO`, `GANO`) ya da listede hücreden girilir; değer 0–4 aralığında olmalı.
   - Boş bırakmak siler. Dönem listesinde olmayan numara alınmaz, raporlanır.
6. **Snapshot**:
   - Sınav tamamlanırken harf şeması sınava kopyalanır. Mevcut tamamlanmış sınavlara migration varsayılan şemayı yazdı.
   - Dönem değerlendirmesi ilk açılınca tüm kurallar dönem kaydına kopyalanır. Yönetici kuralları değiştirse de rapor değişmez; uyarı çıkar ve onaylı **"Güncel kurallarla yeniden hesapla"** düğmesi görünür.
   - Notlar kopyalanmaz, her açılışta sınavlardan okunur.

**Sizin eklediğiniz iki kural:**
- (a) Hiçbir sınava girmeyen öğrenci FF / Kaldı olur ama ayrıca **"Sınavlara girmedi"** diye işaretlenir ve süzülebilir. Giren sayılmaz; başarı oranına ve dağılımlara katılmaz. "Kaldı" süzgeci yalnız sınavlara girip kalanları gösterir.
- (b) Öğrenci yalnızca bazı sınav listelerinde varsa raporun üstünde uyarı verilir. Satırında "Vize listesinde yok" rozeti çıkar ve **"Eksik liste"** süzgeciyle listelenir.
  - Ana listeler: vize ve final (final yoksa bütünleme). Bütünleme listesinde olmamak normal sayılır, uyarı verilmez.

**Kendi verdiğim kararlar** (GEREKSINIMLER'e işlendi, itirazınız varsa değiştiririm):
- Harf süzgeci (grafikteki çubuk ya da düğme), grafikle tutarlı olsun diye yalnız sınavlara girenleri gösterir.
- Taslak (tamamlanmamış) sınav dönem hesabına katılmaz; raporda "… sınavı tamamlanmadığı için katılmadı" uyarısı çıkar.
- Not düzenleme tablosunun Harf sütunu:
  - Taslak sınavda güncel şemayı kullanır, tamamlanınca şema donar.
  - "Düzenlemeye Aç" ile açılıp yeniden tamamlanan sınava o anki şema yeniden kopyalanır (analiz eşikleriyle aynı davranış).
- Dönem çıktı başarısı:
  - Her öğrencide vize ve etkin sınavın çıktı başarısı 40/60 ağırlıkla birleştirilir.
  - Çıktının olmadığı ya da hesaplanamadığı sınavın ağırlığı diğerine geçer.
  - Sınıf değeri, bu öğrenci değerlerinin ortalamasıdır.
- Dönem Excel'i (4 sayfa) CLAUDE.md'ye göre Aşama 9'da; "Excel İndir" düğmesi şimdilik pasif ve ipucunda bunu söylüyor.

## Elle hesaplanmış örnek (birim testinde, belgeli)
| Öğr. | Vize | Final | Büt | Etkin | Ağırlıklı | Harf | Durum |
|---|---|---|---|---|---|---|---|
| 1 | 50 | 70 | – | 70 | 20 + 42 = 62 | CC | Geçti |
| 2 | 40 | 30 | 75 | 75 (büt) | 16 + 45 = 61 | CC | Geçti |
| 3 | 80 | 55 | 40 | 55 (final) | 32 + 33 = 65 | CC | Geçti |
| 4 | 63 | 89 | – | 89 | 78,6 → 79 | CB | Geçti |
| 5 | 63 | 52 | – | 52 | 56,4 → 56 | DC | Şartlı (GANO 2,60 → Geçti, 2,40 → Kaldı) |
| 6 | 90 | – | – | – | 36 | FF | Kaldı |
| 7 | 95 | 92 | – | 92 | 93,2 → 93 | AA | Geçti |
| 8 | – | – | – | – | 0 | FF | Kaldı, "Sınavlara girmedi" |

- **Sınıf**: Giren 7, Geçti 5, Şartlı 1, Kaldı 1 (+1 girmedi). Başarı 5/7 = %71,43. Ağırlıklı ortalama 452/7 = 64,57.
- Sistem tablodaki sonuçların hepsini birebir veriyor.
- Not: tabloyu ilk yazarken 3. öğrencinin harfini yanlışlıkla CB yazmıştım (65, CB'nin alt sınırı 70'in altında kalıyor, doğrusu CC). Test bu hatayı yakaladı; düzeltilen tablo yukarıda.
- Ayrıca elle hesaplanmış dönem çıktı örneği: (68 + 100 + 70) / 3 = %79,33. Entegrasyon testinde de API üzerinden aynı türde 6 öğrencilik örnek var.

## Yapılanlar (kısa)
- **Dönem Değerlendirme sayfası** (§9.4):
  - Kartlar: Toplam, Ağırlıklı Ortalama, Başarı Oranı ("Başarılı · Şartlı · Başarısız"), Sınav Ağırlığı. Kural bilgisi ve uyarılar; Vize / Final kısayolları ve Yazdır.
  - Grafikler: Sınav Ortalamaları Karşılaştırması, Dönem Başarı Özeti (halka ve sınav istatistikleri), Harf Notu Dağılımı (çubuğa tıklayınca süzer), Ağırlıklı Puan Dağılımı (ortalama aralığı vurgulu).
  - Öğrenme Çıktıları (Dönem) tablosu.
  - Tüm Öğrenci Listesi: Vize / Final / Büt / Etkin / Ağırlıklı / Harf / Durum / GANO. Harf ve durum süzgeçleri, arama, sıralama, hücrede GANO. **GANO Yükle** penceresi.
- **Aşama 7'den devredenler**:
  - Not düzenleme tablosuna ve Excel'ine **Harf Notu** sütunu eklendi.
  - Açık uçlu analize öğrencinin harf notu ve **Harf Notu Dağılımı** eklendi; aynısı çoktan seçmeli analize de eklendi.
  - İki analiz Excel'ine harf sütunu ve harf dağılımı eklendi.
- **Ders sayfası**: "Dönem Değerlendirmesini Aç" artık sayfayı açıyor.

## Commit'ler
1. `feat(donem)`: dönem değerlendirme, harf notu ve GANO (backend: Domain, Application, API, migration, Excel, testler)
2. `feat(donem)`: dönem değerlendirme sayfası, harf notu sütunu ve dağılımı (frontend)
3. `docs`: Aşama 8 kararları, ILERLEME ve bu özet

## Elle test listesi
Sunucular arka planda açık: http://localhost:5173 (`hoca@selcuk.edu.tr` / `hoca10003*`). Durdurmak için `./demo-durdur.sh`.
1. **Açılış**:
   - BIL301 → Dönem Değerlendirme kartı açık olmalı → "Dönem Değerlendirmesini Aç".
   - 110 öğrenci, 108 giren, "2 sınavlara girmedi" görünmeli. Başarı %47,2 (Başarılı 51 · Şartlı 18 · Başarısız 39), ağırlıklı ortalama 56,65 olmalı.
2. **Hesap kontrolü**: Listeden bir öğrenciyi elle hesaplayın: vize × 0,4 + final × 0,6, sonra yuvarlayın. Örnek: 003301090 → 48 × 0,4 + 35 × 0,6 = 40,2 → 40, FF.
3. **Harf süzgeci**:
   - Harf Notu Dağılımı'nda DC çubuğuna tıklayın: liste 18 DC'liye süzülmeli, diğer çubuklar soluklaşmalı.
   - "DC süzgecini kaldır" ile geri dönün.
4. **GANO, tablodan** (kabul ölçütü 9):
   - Bir DC'linin GANO hücresine `2,60` yazıp Enter'a basın: durum "Geçti (GANO)" olmalı.
   - `2,40` yazınca "Kaldı (GANO)", silince yeniden "Şartlı" olmalı.
   - `4,5` yazınca hata mesajı çıkmalı.
5. **GANO, Excel'den**:
   - "GANO Yükle" → `tools/ornek-veri/cikti/gano.xlsx`. 110 öğrencinin yazıldığı söylenmeli ve Şartlı sayısı 0'a düşmeli.
   - Sonra hücrelerden birkaçını silerek eski haline döndürebilirsiniz.
6. **Sınavlara girmedi**: Durum süzgecinde "Sınavlara girmedi (2)" seçilince yalnız bu iki öğrenci görünmeli (FF, gri rozet); "Kaldı" süzgecinde görünmemeli.
7. **Eksik liste**:
   - Yeni bir derste Vize ve Final'i açık uçlu girin; finalin listesine vizede olmayan bir öğrenci ekleyin.
   - Raporun üstünde "1 öğrenci yalnızca bazı sınav listelerinde var" uyarısı ve satırda "Vize listesinde yok" rozeti çıkmalı. "Eksik liste" süzgeci onu göstermeli.
8. **Bütünleme**:
   - Aynı derse bütünleme girin; finalden yüksek alan öğrencinin Etkin Sınav sütunu "(Büt)" olmalı, ağırlıklı ortalama ona göre değişmeli.
   - Bütünlemeyi taslak bırakırsanız "Bütünleme sınavı tamamlanmadığı için … katılmadı" uyarısı çıkmalı.
9. **Snapshot** (kabul ölçütü 6). Yönetmelik sayfası Aşama 10'da olduğu için ayar elle değiştirilir:
   - `docker compose exec db psql -U sds -d sds -c "UPDATE sistem_ayarlari SET \"DegerJson\" = jsonb_set(jsonb_set(\"DegerJson\"::jsonb,'{vizeAgirligi}','30'),'{finalAgirligi}','70')::text WHERE \"Anahtar\"='NotlandirmaYonetmeligi'"`
   - Dönem raporunu yenileyin: sonuçlar **değişmemeli**; "Yönetici notlandırma kurallarını değiştirmiş" uyarısı çıkmalı.
   - "Güncel kurallarla yeniden hesapla" → onay: ağırlık kartı "Vize %30 · Final %70" olmalı, ortalamalar değişmeli.
   - Geri almak için aynı komutu 40/60 ile çalıştırıp yeniden hesaplayın.
10. **Harf sütunu ve dağılımı**:
    - BIL301 Final → Sınavı Düzenle → 4. adım: "Harf Notu" sütunu olmalı, girmeyenlerde "–".
    - Final ve Vize analizlerinde öğrencinin harf notu ve "Harf Notu Dağılımı" kartı (Şema: Varsayılan, sürüm 1) olmalı. Excel'lerde de harf sütunu olmalı.
11. **Mobil**: Dönem sayfası dar ekranda yatay taşmamalı; öğrenci tablosu kendi içinde kaymalı.
12. **Yazdır**: Süzgeçler ve düğmeler gizlenmeli, tablo tam çıkmalı.

## Bilinen eksikler
- Dönem Excel'i (4 sayfa) Aşama 9'da.
- Yönetmelik düzenleme sayfası ve birden fazla şema Aşama 10'da; geçme eşiği şimdilik iki yerde tutuluyor (`AnalizKurallari` ve yönetmelik), Aşama 10'da birleşecek.
- GANO değişiklik geçmişi tutulmuyor; yalnızca son değer, giren kişi ve tarih saklanıyor.
