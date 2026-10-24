# Aşama 5 özeti – Puanlama + Not düzenleme

Branch: `asama-5-puanlama-not-duzenleme` (PR #6 ile main'e merge edildi, `65fde7e`).

## Teslim durumu
| Adım | Sonuç |
|---|---|
| Arka plandaki sunucular | ✅ durduruldu (API 5080 ve Vite 5173 kapalı; Docker `db` çalışıyor) |
| Deneme veritabanı (`sds_e2e`) | ✅ silindi |
| Push | ✅ `origin/asama-5-puanlama-not-duzenleme` |
| PR / Merge | ✅ PR #6, CI yeşil, 2026-10-24'te main'e merge edildi (`65fde7e`) |

## Kontrol sonuçları (yerel)

| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| `dotnet test` (birim) | ✅ 420/420 (önceki 367 + 53 yeni) |
| `dotnet test` (entegrasyon, Testcontainers) | ✅ 36/36 (önceki 29 + 7 yeni) |
| `npm run lint` | ✅ temiz |
| `npm test` (Vitest) | ✅ 45/45 (önceki 33 + 12 yeni) |
| `npm run build` | ✅ (sihirbaz ayrı parça: ana paket 431 kB, 500 kB uyarısı yok) |
| Playwright uçtan uca (ayrı `sds_e2e` veritabanı, sonra silindi) | ✅ 3. adım kaydı → 4. adım; kalem ekleme; Excel'den proje notu; hücrede +10 / −5; aralık dışı değer uyarısı; seçililere aynı değer; elle düzeltme + geçmiş + kaldırma; %100 uyarısı; sıralama/arama; Excel'e Aktar; Notları Kaydet; **3. adımda eşleşme geri alınıp yeniden kaydedilince tüm değerler aynı**; mobil (taşma yok); konsol hatası yok |

## Commit'ler
1. `feat(puanlama)`: ham puan, ek not kalemleri, elle düzeltme ve özet istatistik kuralları (Domain + birim testleri + migration + GEREKSINIMLER kararları)
2. `feat(api)`: not düzenleme uçları, Excel'den ek not yükleme ve Excel'e aktarma (+ entegrasyon testleri)
3. `feat(not-duzenleme)`: sihirbazın 4. adımı (arayüz)
4. `fix(not-duzenleme)`: ağırlık toplamı %100'ü aşınca soru sorulmadan hata (uçtan uca denemede bulundu)
5. `docs`: ILERLEME, GEREKSINIMLER, bu özet

## Yapılanlar (kısa)
- **Aşama 4'teki sorun çözüldü**: ek not kalemleri, değerleri ve elle düzeltmeler artık sınav öğrencisi satırına değil **öğrenci numarasına** bağlı.
  3. adım (ya da 1–2. adım) değişip yeniden kaydedilince sınav öğrencileri baştan oluşsa da hiçbiri silinmez, aynı numaraya yeniden uygulanır; yalnızca 4. adımın onayı düşer.
  Testleri: Domain'de 6 senaryo (eşleşme geri alma, eşleştirme sıfırlama, liste + optik yeniden yükleme, anahtar sıfırlama, listeden çıkıp geri gelen öğrenci,
  girmiş öğrencinin girmedi olması) ve örnek veriyle bir entegrasyon testi (eşleşme geri alınır, ikinci şube listesi silinip yeniden yüklenir, kaydedilir →
  kalemler, tüm değerler, elle düzeltme ve özet istatistik birebir aynı; sınav öğrencilerinin kimlikleri yeni).
- **Ham puan**: öğrencinin kitapçığının anahtarıyla, çoklu doğru destekli; `PuanYuvarlama` ile tam sayı. Anahtarda eşleştirmeyi etkilemeyen bir düzeltme yapılırsa yeniden hesaplanır.
- **Ek not kalemleri**: istenen sayıda, adlı, her biri ayrı sütun; **ek puan** (−Maks…+Maks, ceza olabilir) ya da **ağırlıklı not** (0–100, ağırlık; toplam ≤ %100).
  Değer girişi: hücrede, seçililere aynı değer, Excel'den (hedef kalem: mevcut ya da yeni; listede olmayan / boş / hatalı satırlar raporlanır; dolu şablon indirilebilir).
  Ağırlıklar %100'e ulaşırsa kaydetmeden önce "Sınav puanı nota hiç katılmayacak, emin misiniz?" sorulur.
- **Elle düzeltme**: ham puan (kalemler ona uygulanır) ya da düzeltilmiş puan (doğrudan son puan); kaldırılabilir; geçmişi (kim, ne zaman, eski → yeni, açıklama) pencerede.
  Sonradan hesaplanan puan değişirse tabloda ⚠ ile belirtilir.
- **Özet istatistik** (canlı): Toplam / Giren, Ortalama, Medyan, Std. Sapma (örneklem, n−1), En Yüksek, En Düşük; yalnız girenlerin düzeltilmiş puanı.
- **Excel'e Aktar**: her kalem ayrı sütun, elle düzeltilenler açıklamalı, girmeyenler "-", altta özet.

## 2. tur – "Girmedi" görünen öğrenciye elle puan (kullanıcı isteği)
- Optik kağıdı okunamadı / kayboldu: "Girmedi" satırında **Puan Gir** → ham ya da düzeltilmiş puan + **zorunlu açıklama**. Öğrenci "Girdi (elle)" sayılır,
  saklı kalem değerleri uygulanır, istatistiklere katılır, geçmişe açıklamasıyla ("optik kaydı yokken girildi") yazılır. Puan kaldırılınca yeniden "Girmedi".
- Ayrım: öğrenci *girmişken* yapılıp sonradan girmedi olan bir düzeltme (o optik kaydı başkasınınmış) yine uygulanmaz. Kağıt sonradan bulunup eşleşirse elle puan
  kalır, ⚠ "hesaplanan puan değişti" işareti çıkar.
- Testler: birim +6 (açıklama zorunlu, ham ile girdi sayılma + kalem + istatistik + geçmiş, yalnız düzeltilmiş puan, kaldırınca girmedi, eşleştirme yeniden
  kaydedilince korunma, kağıt sonradan bulununca), entegrasyon +1 (API, istatistik, geçmiş, Excel "Girdi (elle)", 3. adım sonrası korunma, kaldırma).
- Kontroller: build 0 uyarı, birim **426/426**, entegrasyon **37/37**, lint temiz, Vitest 45/45, frontend build ✅.

## Sizin onayınızı bekleyen küçük varsayımlarım
✅ 1, 2 ve 4 onaylandı; 3 yukarıdaki 2. turla değişti.
1. Değeri girilmemiş kalem **0** sayılır (proje notu girilmemiş öğrencinin proje notu 0).
2. Elle girilen puanlar **tam sayı** olmalıdır (sınav puanı tam sayı olduğu için).
3. ~~Sınava girmeyen öğrencinin puanı elle düzeltilemez.~~ → Açıklamayla girilebilir, öğrenci girmiş sayılır.
4. Eşleştirmede göz ardı edilen kayıtlar not tablosunda gösterilmez (sayısı tablonun altında yazar).

## Bilinen eksikler
Ayrıntı `ILERLEME.md` › Aşama 5'te. Kısaca: **Harf Notu sütunu yok** (harf şeması Aşama 8/10'da gelecek); 5. adım ve sınavın "Tamamlandı"ya geçmesi Aşama 6'da;
kalem değerlerinin değişiklik geçmişi tutulmuyor (yalnızca son değer + kim/ne zaman; elle puan düzeltmelerinin tam geçmişi var); Excel yüklemesinde önizleme yok;
listeden çıkan öğrencinin saklı değerleri için temizleme düğmesi yok; kalem sütun sırası değiştirilemez.

## Elle deneme listesi
Başlatma: `docker compose up -d db`, `cd backend && dotnet run --project src/Sds.Api`, `cd frontend && npm run dev` → http://localhost:5173, `hoca@selcuk.edu.tr` / `hoca10003*`.
Örnek dosyalar `tools/ornek-veri/cikti/` (yoksa `cd tools/ornek-veri && dotnet run -- uret`).

1. Bir derste Vize → Çoktan Seçmeli sihirbazı Aşama 4 listesindeki gibi 3. adıma getirin (`optik.txt`, iki şube listesi, anahtar A optikten, B metinden).
   3. adımda **Tümünü Onayla** → **Eşleştirmeyi Kaydet**. Sayfa kendiliğinden **4. adıma** geçmeli; adım göstergesinde ilk üç adım ✓.
2. Özet kartları: **Toplam / Giren 110 / 108**, Ortalama 55,96, Medyan 58, Std. Sapma 19,96, En Yüksek 92, En Düşük 12. Tabloda 110 satır; girmeyen 2 öğrencide "Girmedi" rozeti ve "–".
3. **+ Not Kalemi Ekle** → Ad "Proje", Tür "Ağırlıklı not", Ağırlık 30. Pencerede "Sınav puanının ağırlığı: %70" yazmalı. Ekleyin: tabloda **Proje (%30)** sütunu çıkmalı.
4. **Excel'den Not Yükle** → "Mevcut bir kalem: Proje (%30)" seçili → `proje-notlari.xlsx` → **Yükle**. Sonuç: "Proje kalemine **108** öğrencinin değeri yazıldı" ve
   "listesinde olmayan 1 satır: Satır 110: 249999999 LİSTEDE OLMAYAN ÖĞRENCİ". Düzeltilmiş puanlar değişmeli (ham × 0,7 + proje × 0,3, yuvarlanmış).
5. **+ Not Kalemi Ekle** → "Sunum", Tür "Ek puan". Bir öğrencinin Sunum hücresine `10` yazıp Enter: düzeltilmiş puanı 10 artmalı (100'ü geçmemeli). Başka birine `-5`: 5 düşmeli.
6. Proje hücresine `150` yazıp Enter: hücre kırmızı olmalı, üzerine gelince "0 ile 100 arasında olmalı." görünmeli, kaydedilmemeli. Esc ile eski değere dönün.
7. Üç öğrenciyi seçin → **Seçililere Aynı Değer (3)** → Kalem "Sunum (ek puan)", değer `5` → **3 Öğrenciye Uygula**. Toast ve üçünde 5 görünmeli. Aynı işlemi boş değerle yapınca değerler silinmeli.
8. Bir öğrencide **Düzelt** → Ham puan `90`, açıklama "İtiraz" → **Kaydet**. Tabloda ham puanın yanında **elle** rozeti; düzeltilmiş puan yeni ham puandan hesaplanmalı
   ve penceredeki "Düzeltilmiş puan" kutusu da yeni değeri göstermeli. Geçmişte "Ham puan: X → 90 · Demo Öğretim Üyesi · tarih · İtiraz". **Düzeltmeyi Kaldır** → eski değer, geçmişte "düzeltme kaldırıldı".
9. Aynı pencerede Düzeltilmiş puana `70,5` → "Puan 0 ile 100 arasında bir tam sayı olmalıdır." hatası. `77` → düzeltilmiş puan 77, kalemler artık bu öğrencinin sonucunu etkilememeli.
10. **+ Not Kalemi Ekle** → "Ödev", Ağırlıklı, `70` → **Kalemi Ekle**: "**Sınav puanı nota hiç katılmayacak, emin misiniz?**" uyarısı çıkmalı. Vazgeçin. (Excel'den yeni kalem olarak %70 yüklemeyi denediğinizde de aynı uyarı çıkmalı.)
    Ağırlığı `80` yapınca soru sorulmadan "Ağırlıklı kalemlerin toplamı %100'ü geçemez (şu an %110)." hatası çıkmalı. `70` ile **Evet, kaydet** derseniz
    kalem eklenir ve kalem satırında kırmızı "Sınav puanının ağırlığı %0 — sınav puanı nota katılmıyor" yazar (denemeden sonra Ödev'i ✎ → Sil ile kaldırın).
11. Kalem başlığındaki ✎ ile Sunum'u "Ağırlıklı not"a çevirmeyi deneyin: −5 değeri olduğu için "yeni türün aralığına uymuyor" hatası çıkmalı.
12. Başlıklara tıklayarak sıralayın (Düzeltilmiş Puan azalan; Proje sütunu); arama kutusuna `şahin` yazın: yalnız Şahin'ler kalmalı.
13. **Excel'e Aktar** → `BIL301_VIZE_Notlar.xlsx` inmeli: sütunlar Sıra, Öğrenci No, Ad Soyad, Kitapçık, Ham Puan, Proje (%30), Sunum (ek puan), Düzeltilmiş Puan, Durum, Açıklama;
    numaralar metin (baştaki sıfırlar duruyor), girmeyenlerde "-", elle düzeltilen satırda açıklama, altta Özet (std. sapma ekrandakiyle aynı). **Şablon İndir** → 110 öğrencili OGRENCINO/ADSOYAD/SINAVNOTU.
14. **Notları Kaydet** → "Notlar kaydedildi" ve adım göstergesinde 4. adım ✓; ders sayfasında kart "4/5 adım tamamlandı".
15. **Asıl sorun:** **← Geri** ile 3. adıma dönün. Bekleyen Eşleştirmeler'de bir `BOS-…` kaydını **Geri Al**, öneriyi yeniden **Onayla**, **Eşleştirmeyi Kaydet**.
    4. adımda Proje/Sunum değerleri, elle rozetli puanlar ve özet istatistikler **öncekiyle aynı** olmalı; yalnızca "Notları Kaydet" düğmesi yeniden görünmeli (onay düştü).
16. Aynısını 1. adımda ikinci şube listesini **Kaldır**ıp yeniden yükleyerek deneyin: onay penceresinde "Not düzenlemede girdiğiniz ek notlar ve elle düzeltmeler silinmez…" notu olmalı;
    3. adımda önerileri onaylayıp kaydedince 4. adımdaki her şey yerinde olmalı.
    (Listeden çıkan öğrencinin değerlerinin saklanıp geri gelince uygulanması ve "listede olmayan öğrenci" uyarısı birim testiyle doğrulandı; elle denemesi
    onlarca optik kaydını tek tek göz ardı etmeyi gerektirdiği için listede yok.)
17. **Sıfırla** (4. adım) → onay → tüm kalemler silinmeli, elle düzeltmeler kalkmalı; bir öğrencinin Düzelt penceresinde geçmiş hâlâ görünmeli ("Not düzenleme sıfırlandı").
18. Mobil genişlikte (≈390 px) 4. adım: kartlar iki sütun, tablo yatay kayar, sayfa taşmaz.
19. **Girmedi öğrenciye puan:** girmeyen bir öğrencinin satırında **Puan Gir** → açıklamasız Kaydet: "açıklama zorunludur" hatası. Açıklama "Optik kağıdı okunamadı",
    ham puan 64 → satırda "Elle girildi" rozeti, Toplam / Giren **110 / 109**, ortalama değişmeli; geçmişte "puan yok → 64 · optik kaydı yokken girildi".
    3. adıma dönüp eşleştirmeyi yeniden kaydedin: hâlâ 109 giren. **Düzeltmeyi Kaldır** → yeniden "Girmedi", 108 giren. Excel'de durum "Girdi (elle)".
20. Yetki: `yonetici.hoca@selcuk.edu.tr` / `yonetici.hoca10002*` ile aynı sihirbaz adresi açılmamalı ("Ders bulunamadı ya da bu derse erişim yetkiniz yok.").
