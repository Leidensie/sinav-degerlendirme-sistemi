# Aşama 4 özeti – Çoktan seçmeli sihirbaz 1–3

Branch: `asama-4-cs-sihirbaz-1-3` → `main` (merge edildi).

## Teslim durumu
| Adım | Sonuç |
|---|---|
| Arka plandaki sunucular | ✅ durduruldu (API 5080 ve Vite 5173 kapalı; Docker `db` çalışıyor) |
| Push | ✅ `origin/asama-4-cs-sihirbaz-1-3` |
| PR | ✅ [#5](https://github.com/Leidensie/sinav-degerlendirme-sistemi/pull/5) |
| CI (PR) | ✅ Backend (build + test) ve Frontend (lint + test + build) geçti |
| Merge | ✅ 2026-10-24, merge commit `52e919b` |
| CI (main, merge sonrası) | ✅ [başarılı](https://github.com/Leidensie/sinav-degerlendirme-sistemi/actions/runs/40088329957) |
| Yerel | `main`'e geçildi, güncel |

## Kontrol sonuçları (yerel)

| Kontrol | Sonuç |
|---|---|
| `dotnet build -c Release` | ✅ 0 uyarı, 0 hata |
| `dotnet test` (birim) | ✅ 367/367 (önceki 249 + 118 yeni) |
| `dotnet test` (entegrasyon, Testcontainers) | ✅ 29/29 (önceki 21 + 8 yeni) |
| `npm run lint` | ✅ temiz |
| `npm test` (Vitest) | ✅ 33/33 (önceki 13 + 20 yeni) |
| `npm run build` | ✅ |
| Playwright uçtan uca (ayrı `sds_e2e` veritabanı, sonra silindi) | ✅ yeni sınav → dosyalar → yenileme → anahtar (optikten + metin) → yenileme → öneri + 2 elle eşleştirme → yenileme → kaydet → ders kartı → mobil; konsol hatası yok |

## Commit'ler
1. `feat(sinavlar)`: sınav taslağı, cevap anahtarı ve eşleştirme kuralları (Domain + birim testleri)
2. `feat(ornek-veri)`: kesik satırlı optik dosyası
3. `feat(api)`: sihirbaz uçları, sistem ayarları, `SinavTaslagi` migration'ı, entegrasyon testleri
4. `feat(sinav-sihirbazi)`: arayüz (3 adım, Stepper, ders kartı)
5. `docs`: ILERLEME, GEREKSINIMLER kararları, bu özet
6. `feat(eslestirme)`: numarası boş ya da tutmayan kayıtlara ad soyad benzerliğiyle öneri (2. tur)

## Yapılanlar (kısa)
- **Taslak sunucuda**: her değişiklik hemen kaydedilir, sayfa yenilense de kalınan adımdan açılır. Önceki bir adım değişirse ona bağlı veriler sıfırlanır; tamamlanmış adımları etkileyecek değişiklikte arayüz önce sorar.
- **Adım 1**: optik (.txt) + 1–2 sınıf listesi, satır numaralı hata/uyarı, numarası boş kayıt bildirimi, sınav türü uyuşmazlık uyarısı, format bilgisi ve liste yardımı.
- **Adım 2**: maks. puan, kitapçık sayısı (optikten önerilir), soru sayısı (optikten önerilir), dinamik/elle puan, çoklu doğru; her kitapçıkta Optikten Seç / Şık Şık / Metin (aynı veri). Seçilen satır öğrenci sayılmaz.
- **Adım 3**: otomatik tam eşleşme, benzer numara önerisi ve numarası boş/tutmayan kayıtlarda ad soyad önerisi (onaylı), elle eşleştirme, göz ardı, geri al, kitapçık seçimi, bekleyen eşleştirmeler, hatalı optik satırı uyarısı, renk kodları, "herkes katılmış" ekranı. Kaydedince eşleşmeyenler "girmedi" (puan -1) olur.

## Bilinen eksikler
Ayrıntı `ILERLEME.md` › Aşama 4'te. Kısaca: 4–5. adımlar yok; 3. adım yeniden kaydedilince sınav öğrencileri baştan oluşur (Aşama 5'te ele alınmalı); tamamlanmış sınav düzenleme akışı ve açık uçlu taslak yok; sınav türü kodları `[AÇIK]`.

## Örnek veri dosyaları
`tools/ornek-veri/cikti/` (git'e girmez). Yeniden üretmek için: `cd tools/ornek-veri && dotnet run -- uret`.
Özel durumların satır numaraları `cikti/OZET.md`'de, anahtarlar `cikti/cevap-anahtari.txt`'de.

## Elle deneme listesi
Başlatma: `docker compose up -d db`, `cd backend && dotnet run --project src/Sds.Api`, `cd frontend && npm run dev` → http://localhost:5173, `hoca@selcuk.edu.tr` / `hoca10003*`.

1. Bir ders açın → ders sayfası → Vize kartı → **Yeni Sınav Girişi** → **Çoktan Seçmeli**. Sihirbaz 1. adımda açılmalı.
2. **Optik Dosyası Seç** → `optik.txt`. "109 satır · 25 soruluk · Windows-1254" ve "2 adet numarası boş kayıt…" uyarısı görünmeli. İleri pasif kalmalı.
3. **Sınıf Listesi Seç** → `sinif-listesi-sube-1.xlsx`, sonra **İkinci Şubenin Listesini Ekle** → `sinif-listesi-sube-2.xlsx`. Sayaç 2/2 ve "Birleşik listede 110 öğrenci" görünmeli, ekleme düğmesi pasif olmalı.
4. Sayfayı yenileyin (F5): dosyalar durmalı. **İleri**.
5. Adım 2: kitapçık sayısı 2 (A, B), soru sayısı 25, "Her soru 4 puan" gelmeli. A panelinde 1. satırı (`000000000 CEVAP ANAHTARI`) **Seç**.
6. B panelinde **Metin Olarak Yapıştır** → `cevap-anahtari.txt`'deki B satırını yapıştırın; önce bir harf eksik yapıştırıp "Metinde 24 soru var" uyarısını görün. **Şık Şık İşaretle** sekmesinde aynı şıklar seçili olmalı.
7. Çoklu doğru kapalıyken metne `[CD]` yazın: hata çıkmalı. Seçeneği açınca kabul edilmeli; sonra eski haline getirin.
8. "Puanları Dinamik Dağıt"ı kapatın: soru puanları girilebilir olmalı, toplam 100 değilse panelde kırmızı uyarı ve İleri pasif olmalı. Tekrar açın.
9. "Taslak kaydedildi" yazısını gördükten sonra sayfayı yenileyin: anahtarlar durmalı, paneller kapalı (özet + Düzenle) açılmalı. **İleri**.
10. Adım 3: Eşleşen 105, Öneri 3, eşleşmemiş optik 3. Öneriler panelinde `043301078 ↔ 243301078` ("Benzer numara", farklı hane vurgulu), `BOS-01 ÖZLEM YAVUZ ↔ 233301044 Özlem YAVUZ` ve `BOS-02 DİLEK CAN ↔ 233301035 Dilek CAN` ("Ad benzerliği") olmalı. Birini **Onayla**, kalanları **Tümünü Onayla**.
11. Elle eşleştirmeyi denemek için Bekleyen Eşleştirmeler'den bir BOS kaydını **Geri Al**. Ad önerisi yeniden çıkar; bu kez öneriyi kullanmadan optik listesinde kaydı, sınıf listesinde öğrenciyi işaretleyip **Seçili Kayıtları Eşleştir**. Bekleyen Eşleştirmeler'de kaynağı "Elle" görünmeli.
12. Sayfayı yenileyin: eşleştirmeler durmalı. "2 öğrenci sınava girmedi olarak kaydedilir" yazmalı. **Eşleştirmeyi Kaydet** → yeşil onay kutusu.
13. Ders sayfasına dönün: Vize kartında "Taslak", "3/5 adım tamamlandı", **Kaldığınız Yerden Devam Edin** olmalı. **Dersi Sil** pasif olmalı.
14. Adım 1'e dönüp bir sınıf listesini kaldırmayı deneyin: "Sonraki adımlar etkilenecek" onayı çıkmalı (Vazgeç).
15. Kartın ⋮ menüsünden **Sınavı Sil** → onay → kart boşalmalı, ders silinebilir olmalı.
16. Hatalı satır: yeni bir Vize açıp optik olarak `optik-hatali-satir.txt`, liste olarak `sinif-listesi.xlsx` yükleyin. Adım 1'de "Satır 10: Satır çok kısa…" hatası olmalı. Anahtarı girip 3. adıma geçin: üstte okunamayan satır uyarısı, sınıf listesinde `243301061` yanında "⚠ 10. satır hatalı" görünmeli.
17. Sınav türü uyarısı: Final kartından çoktan seçmeli sınav açıp `optik.txt` yükleyin: "109 kayıtta sınav türü 'Vize' (1) işaretli, ancak bu sınav 'Final'…" uyarısı çıkmalı, dosya yine de kabul edilmeli.
18. Kitapçık seçimi: `optik.txt`'yi metin düzenleyicide kopyalayıp bir öğrencinin 32. karakterdeki kitapçık harfini boşluk yapın, bu dosyayla deneyin. Adım 2'de "1 optik kaydının kitapçık bilgisi boş…" uyarısı çıkmalı. Adım 3'te "Kitapçığı Belirsiz Kayıtlar" panelinden seçim yapılmadan kaydedilememeli.
19. Yetki: başka bir hesapla (`yonetici.hoca@selcuk.edu.tr` / `yonetici.hoca10002*`) sihirbaz adresini açın: "Ders bulunamadı ya da bu derse erişim yetkiniz yok." görünmeli.
